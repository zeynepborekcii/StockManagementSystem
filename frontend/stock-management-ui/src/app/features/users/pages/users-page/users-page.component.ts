import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize, forkJoin } from 'rxjs';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { Table, TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { ROLE_NAMES, AppRole } from '../../../../core/constants/roles';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { Warehouse } from '../../../warehouses/models/warehouse.model';
import { WarehousesApiService } from '../../../warehouses/services/warehouses-api.service';
import { UserDetailsDialogComponent } from '../../components/user-details-dialog/user-details-dialog.component';
import { UserFormDialogComponent } from '../../components/user-form-dialog/user-form-dialog.component';
import { UserWarehouseDialogComponent } from '../../components/user-warehouse-dialog/user-warehouse-dialog.component';
import { CreateUserRequest } from '../../models/create-user-request.model';
import { UserListItem } from '../../models/user-list-item.model';
import { UsersApiService } from '../../services/users-api.service';

type UserStatusFilter = 'all' | 'active' | 'inactive';
type UserListView = UserListItem & { fullName: string; roleSearch: string; warehouseSearch: string };

@Component({
  selector: 'app-users-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    ConfirmDialogModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    SelectModule,
    TagModule,
    ToastModule,
    TooltipModule,
    BackButtonComponent,
    TranslatePipe,
    UserFormDialogComponent,
    UserDetailsDialogComponent,
    UserWarehouseDialogComponent
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './users-page.component.html',
  styleUrl: './users-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class UsersPageComponent implements OnInit {
  private readonly usersApiService = inject(UsersApiService);
  private readonly warehousesApiService = inject(WarehousesApiService);
  private readonly authService = inject(AuthService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly translationService = inject(TranslationService);

  readonly users = signal<UserListItem[]>([]);
  readonly availableWarehouses = signal<Warehouse[]>([]);
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly searchTerm = signal('');
  readonly statusFilter = signal<UserStatusFilter>('all');
  readonly roleFilter = signal<AppRole | null>(null);
  readonly isFormVisible = signal(false);
  readonly isWarehouseDialogVisible = signal(false);
  readonly warehouseDialogUser = signal<UserListItem | null>(null);
  readonly detailsUser = signal<UserListItem | null>(null);

  readonly currentUser = this.authService.currentUser;
  readonly canManageUsers = this.authService.isSuperAdmin;

  readonly availableCreateRoles = computed<AppRole[]>(() =>
    this.canManageUsers() ? [ROLE_NAMES.admin, ROLE_NAMES.user] : []
  );

  readonly usersView = computed<UserListView[]>(() =>
    this.users()
      .filter((user) => {
        const statusFilter = this.statusFilter();

        if (statusFilter === 'active') {
          return user.isActive;
        }

        if (statusFilter === 'inactive') {
          return !user.isActive;
        }

        return true;
      })
      .filter((user) => {
        const roleFilter = this.roleFilter();
        return !roleFilter || user.roles.includes(roleFilter);
      })
      .map((user) => ({
        ...user,
        fullName: this.buildFullName(user),
        roleSearch: user.roles.map((role) => this.translationService.translate(`roles.${role}`)).join(' '),
        warehouseSearch: user.assignedWarehouses.map((warehouse) => `${warehouse.name} ${warehouse.code}`).join(' ')
      }))
      .sort((first, second) => first.fullName.localeCompare(second.fullName))
  );

  readonly activeUserCount = computed(() => this.users().filter((user) => user.isActive).length);
  readonly adminUserCount = computed(
    () =>
      this.users().filter(
        (user) => user.roles.includes(ROLE_NAMES.superAdmin) || user.roles.includes(ROLE_NAMES.admin)
      ).length
  );
  readonly standardUserCount = computed(() => this.users().filter((user) => user.roles.includes(ROLE_NAMES.user)).length);
  readonly filteredUserCount = computed(() => this.usersView().length);

  readonly statusOptions = computed(() => [
    { label: this.translationService.translate('users.filters.allStatuses'), value: 'all' as UserStatusFilter },
    { label: this.translationService.translate('common.status.active'), value: 'active' as UserStatusFilter },
    { label: this.translationService.translate('common.status.inactive'), value: 'inactive' as UserStatusFilter }
  ]);

  readonly roleOptions = computed(() => [
    { label: this.translationService.translate('users.filters.allRoles'), value: null as AppRole | null },
    { label: this.translationService.translate('roles.SuperAdmin'), value: ROLE_NAMES.superAdmin },
    { label: this.translationService.translate('roles.Admin'), value: ROLE_NAMES.admin },
    { label: this.translationService.translate('roles.User'), value: ROLE_NAMES.user }
  ]);

  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('users.table.pageReport', {
      first: '{first}',
      last: '{last}',
      totalRecords: '{totalRecords}'
    })
  );

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading.set(true);

    forkJoin({
      users: this.usersApiService.getUsers(),
      warehouses: this.warehousesApiService.getWarehouses()
    })
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: ({ users, warehouses }) => {
          this.users.set(users);
          this.availableWarehouses.set(warehouses);
        },
        error: (error) => {
          this.showError(this.translationService.translate('users.messages.loadError'), error);
        }
      });
  }

  applyGlobalFilter(table: Table, event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchTerm.set(value);
    table.filterGlobal(value, 'contains');
  }

  clearFilters(table: Table): void {
    this.searchTerm.set('');
    this.statusFilter.set('all');
    this.roleFilter.set(null);
    table.clear();
  }

  openCreateDialog(): void {
    this.isFormVisible.set(true);
  }

  closeFormDialog(): void {
    this.isFormVisible.set(false);
  }

  createUser(request: CreateUserRequest): void {
    this.isSaving.set(true);

    this.usersApiService
      .createUser(request)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (createdUser) => {
          this.users.update((users) => [createdUser, ...users]);
          this.closeFormDialog();
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('users.messages.createdTitle'),
            detail: this.translationService.translate('users.messages.createdDetail', {
              name: this.buildFullName(createdUser)
            })
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('users.messages.createError'), error);
        }
      });
  }

  openWarehouseDialog(user: UserListItem): void {
    if (!this.canManageWarehouseAssignments(user)) {
      return;
    }

    this.warehouseDialogUser.set(user);
    this.isWarehouseDialogVisible.set(true);
  }

  closeWarehouseDialog(): void {
    this.isWarehouseDialogVisible.set(false);
    this.warehouseDialogUser.set(null);
  }

  saveWarehouseAssignments(warehouseIds: string[]): void {
    const user = this.warehouseDialogUser();

    if (!user) {
      return;
    }

    this.isSaving.set(true);

    this.usersApiService
      .updateUserWarehouses(user.id, warehouseIds)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (updatedUser) => {
          this.users.update((users) => users.map((item) => (item.id === updatedUser.id ? updatedUser : item)));
          this.closeWarehouseDialog();
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('users.messages.warehousesUpdatedTitle'),
            detail: this.translationService.translate('users.messages.warehousesUpdatedDetail', {
              name: this.buildFullName(updatedUser)
            })
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('users.messages.warehousesUpdateError'), error);
        }
      });
  }

  toggleUserStatus(user: UserListItem): void {
    this.usersApiService.updateUserStatus(user.id, !user.isActive).subscribe({
      next: (updatedUser) => {
        this.users.update((users) => users.map((item) => (item.id === updatedUser.id ? updatedUser : item)));
        this.messageService.add({
          severity: 'success',
          summary: this.translationService.translate(
            updatedUser.isActive ? 'users.messages.activatedTitle' : 'users.messages.deactivatedTitle'
          ),
          detail: this.translationService.translate('users.messages.statusUpdatedDetail', {
            name: this.buildFullName(updatedUser)
          })
        });
      },
      error: (error) => {
        this.showError(this.translationService.translate('users.messages.statusUpdateError'), error);
      }
    });
  }

  openDetails(user: UserListItem): void {
    this.detailsUser.set(user);
  }

  confirmDelete(user: UserListItem): void {
    if (!this.canDeleteUser(user)) {
      return;
    }

    this.confirmationService.confirm({
      header: this.translationService.translate('users.deleteDialog.header'),
      message: this.translationService.translate('users.deleteDialog.message', {
        name: this.buildFullName(user)
      }),
      acceptLabel: this.translationService.translate('common.actions.delete'),
      rejectLabel: this.translationService.translate('common.buttons.cancel'),
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.usersApiService.deleteUser(user.id).subscribe({
          next: () => {
            this.users.update((users) => users.filter((item) => item.id !== user.id));
            this.messageService.add({
              severity: 'success',
              summary: this.translationService.translate('users.messages.deletedTitle'),
              detail: this.translationService.translate('users.messages.deletedDetail', {
                name: this.buildFullName(user)
              })
            });
          },
          error: (error) => {
            this.showError(this.translationService.translate('users.messages.deleteError'), error);
          }
        });
      }
    });
  }

  closeDetails(): void {
    this.detailsUser.set(null);
  }

  getRoleSeverity(role: AppRole): 'contrast' | 'info' | 'secondary' {
    if (role === ROLE_NAMES.superAdmin) {
      return 'contrast';
    }

    if (role === ROLE_NAMES.admin) {
      return 'info';
    }

    return 'secondary';
  }

  buildFullName(user: UserListItem): string {
    const fullName = [user.firstName, user.lastName].filter(Boolean).join(' ').trim();
    return fullName || user.email;
  }

  getWarehouseSummary(user: UserListItem): string {
    if (user.assignedWarehouses.length === 0) {
      return this.translationService.translate('users.fallbacks.noWarehouseAssignments');
    }

    if (user.assignedWarehouses.length === 1) {
      const [warehouse] = user.assignedWarehouses;
      return `${warehouse.name} (${warehouse.code})`;
    }

    return this.translationService.translate('users.table.multipleWarehouses', {
      count: user.assignedWarehouses.length
    });
  }

  getWarehouseCodesSummary(user: UserListItem): string {
    return user.assignedWarehouses.map((warehouse) => warehouse.code).join(', ');
  }

  canToggleStatus(user: UserListItem): boolean {
    const currentUser = this.currentUser();
    return this.canManageUsers() && !!currentUser && currentUser.id !== user.id;
  }

  canManageWarehouseAssignments(user: UserListItem): boolean {
    return this.canManageUsers() && !user.roles.includes(ROLE_NAMES.superAdmin);
  }

  canDeleteUser(user: UserListItem): boolean {
    return this.canToggleStatus(user);
  }

  private showError(summary: string, error: unknown): void {
    this.messageService.add({
      severity: 'error',
      summary,
      detail: this.normalizeError(error)
    });
  }

  private normalizeError(error: unknown): string {
    return this.apiErrorService.getMessage(error);
  }
}
