import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { Table, TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { CustomerFormDialogComponent } from '../../components/customer-form-dialog/customer-form-dialog.component';
import { Customer } from '../../models/customer.model';
import { CustomerUpsert } from '../../models/customer-upsert.model';
import { CustomersApiService } from '../../services/customers-api.service';

type StatusFilter = 'all' | 'active' | 'inactive';

@Component({
  selector: 'app-customers-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    SelectModule,
    TagModule,
    ToastModule,
    TooltipModule,
    BackButtonComponent,
    TranslatePipe,
    CustomerFormDialogComponent
  ],
  providers: [MessageService],
  templateUrl: './customers-page.component.html',
  styleUrl: './customers-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CustomersPageComponent implements OnInit {
  private readonly customersApiService = inject(CustomersApiService);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly translationService = inject(TranslationService);
  private readonly authService = inject(AuthService);

  readonly customers = signal<Customer[]>([]);
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly searchTerm = signal('');
  readonly statusFilter = signal<StatusFilter>('all');
  readonly isFormVisible = signal(false);
  readonly selectedCustomer = signal<Customer | null>(null);
  readonly canManage = computed(() => this.authService.isSuperAdmin());

  readonly customersView = computed(() =>
    this.customers()
      .filter((customer) => {
        const statusFilter = this.statusFilter();
        return statusFilter === 'all' || (statusFilter === 'active' ? customer.isActive : !customer.isActive);
      })
      .sort((first, second) => first.name.localeCompare(second.name))
  );
  readonly activeCount = computed(() => this.customers().filter((customer) => customer.isActive).length);
  readonly passiveCount = computed(() => this.customers().filter((customer) => !customer.isActive).length);
  readonly filteredCount = computed(() => this.customersView().length);
  readonly statusOptions = computed(() => [
    { label: this.translationService.translate('customers.filters.allStatuses'), value: 'all' as StatusFilter },
    { label: this.translationService.translate('common.status.active'), value: 'active' as StatusFilter },
    { label: this.translationService.translate('common.status.inactive'), value: 'inactive' as StatusFilter }
  ]);
  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('customers.table.pageReport', {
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
    this.customersApiService
      .getCustomers()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (customers) => this.customers.set(customers),
        error: (error) => this.showError(this.translationService.translate('customers.messages.loadError'), error)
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
    table.clear();
  }

  openCreateDialog(): void {
    this.selectedCustomer.set(null);
    this.isFormVisible.set(true);
  }

  openEditDialog(customer: Customer): void {
    this.selectedCustomer.set(customer);
    this.isFormVisible.set(true);
  }

  closeFormDialog(): void {
    this.isFormVisible.set(false);
    this.selectedCustomer.set(null);
  }

  saveCustomer(request: CustomerUpsert): void {
    const currentCustomer = this.selectedCustomer();
    const saveRequest = currentCustomer
      ? this.customersApiService.updateCustomer(currentCustomer.id, request)
      : this.customersApiService.createCustomer(request);

    this.isSaving.set(true);
    saveRequest.pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (savedCustomer) => {
        this.upsertCustomer(savedCustomer);
        this.closeFormDialog();
        this.messageService.add({
          severity: 'success',
          summary: this.translationService.translate(
            currentCustomer ? 'customers.messages.updatedTitle' : 'customers.messages.createdTitle'
          ),
          detail: this.translationService.translate('customers.messages.savedDetail', { name: savedCustomer.name })
        });
      },
      error: (error) => this.showError(this.translationService.translate('customers.messages.saveError'), error)
    });
  }

  toggleCustomerStatus(customer: Customer): void {
    this.saveCustomerStatus(customer, !customer.isActive);
  }

  private saveCustomerStatus(customer: Customer, isActive: boolean): void {
    this.isSaving.set(true);
    this.customersApiService
      .updateCustomer(customer.id, { ...customer, isActive })
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (savedCustomer) => {
          this.upsertCustomer(savedCustomer);
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              isActive ? 'customers.messages.activatedTitle' : 'customers.messages.deactivatedTitle'
            ),
            detail: this.translationService.translate('customers.messages.statusUpdatedDetail', { name: savedCustomer.name })
          });
        },
        error: (error) => this.showError(this.translationService.translate('customers.messages.statusUpdateError'), error)
      });
  }

  private upsertCustomer(savedCustomer: Customer): void {
    this.customers.update((customers) => {
      const exists = customers.some((customer) => customer.id === savedCustomer.id);
      return exists
        ? customers.map((customer) => (customer.id === savedCustomer.id ? savedCustomer : customer))
        : [savedCustomer, ...customers];
    });
  }

  private showError(summary: string, error: unknown): void {
    this.messageService.add({ severity: 'error', summary, detail: this.apiErrorService.getMessage(error) });
  }
}
