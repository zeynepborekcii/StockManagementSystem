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
import { SupplierFormDialogComponent } from '../../components/supplier-form-dialog/supplier-form-dialog.component';
import { Supplier } from '../../models/supplier.model';
import { SupplierUpsert } from '../../models/supplier-upsert.model';
import { SuppliersApiService } from '../../services/suppliers-api.service';

type StatusFilter = 'all' | 'active' | 'inactive';

@Component({
  selector: 'app-suppliers-page',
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
    SupplierFormDialogComponent
  ],
  providers: [MessageService],
  templateUrl: './suppliers-page.component.html',
  styleUrl: './suppliers-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SuppliersPageComponent implements OnInit {
  private readonly suppliersApiService = inject(SuppliersApiService);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly translationService = inject(TranslationService);
  private readonly authService = inject(AuthService);

  readonly suppliers = signal<Supplier[]>([]);
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly searchTerm = signal('');
  readonly statusFilter = signal<StatusFilter>('all');
  readonly isFormVisible = signal(false);
  readonly selectedSupplier = signal<Supplier | null>(null);
  readonly canManage = computed(() => this.authService.isSuperAdmin());

  readonly suppliersView = computed(() =>
    this.suppliers()
      .filter((supplier) => {
        const statusFilter = this.statusFilter();
        return statusFilter === 'all' || (statusFilter === 'active' ? supplier.isActive : !supplier.isActive);
      })
      .sort((first, second) => first.name.localeCompare(second.name))
  );
  readonly activeCount = computed(() => this.suppliers().filter((supplier) => supplier.isActive).length);
  readonly passiveCount = computed(() => this.suppliers().filter((supplier) => !supplier.isActive).length);
  readonly filteredCount = computed(() => this.suppliersView().length);
  readonly statusOptions = computed(() => [
    { label: this.translationService.translate('suppliers.filters.allStatuses'), value: 'all' as StatusFilter },
    { label: this.translationService.translate('common.status.active'), value: 'active' as StatusFilter },
    { label: this.translationService.translate('common.status.inactive'), value: 'inactive' as StatusFilter }
  ]);
  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('suppliers.table.pageReport', {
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
    this.suppliersApiService
      .getSuppliers()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (suppliers) => this.suppliers.set(suppliers),
        error: (error) => this.showError(this.translationService.translate('suppliers.messages.loadError'), error)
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
    this.selectedSupplier.set(null);
    this.isFormVisible.set(true);
  }

  openEditDialog(supplier: Supplier): void {
    this.selectedSupplier.set(supplier);
    this.isFormVisible.set(true);
  }

  closeFormDialog(): void {
    this.isFormVisible.set(false);
    this.selectedSupplier.set(null);
  }

  saveSupplier(request: SupplierUpsert): void {
    const currentSupplier = this.selectedSupplier();
    const saveRequest = currentSupplier
      ? this.suppliersApiService.updateSupplier(currentSupplier.id, request)
      : this.suppliersApiService.createSupplier(request);

    this.isSaving.set(true);
    saveRequest.pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (savedSupplier) => {
        this.upsertSupplier(savedSupplier);
        this.closeFormDialog();
        this.messageService.add({
          severity: 'success',
          summary: this.translationService.translate(
            currentSupplier ? 'suppliers.messages.updatedTitle' : 'suppliers.messages.createdTitle'
          ),
          detail: this.translationService.translate('suppliers.messages.savedDetail', { name: savedSupplier.name })
        });
      },
      error: (error) => this.showError(this.translationService.translate('suppliers.messages.saveError'), error)
    });
  }

  toggleSupplierStatus(supplier: Supplier): void {
    this.saveSupplierStatus(supplier, !supplier.isActive);
  }

  private saveSupplierStatus(supplier: Supplier, isActive: boolean): void {
    this.isSaving.set(true);
    this.suppliersApiService
      .updateSupplier(supplier.id, { ...supplier, isActive })
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (savedSupplier) => {
          this.upsertSupplier(savedSupplier);
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              isActive ? 'suppliers.messages.activatedTitle' : 'suppliers.messages.deactivatedTitle'
            ),
            detail: this.translationService.translate('suppliers.messages.statusUpdatedDetail', { name: savedSupplier.name })
          });
        },
        error: (error) => this.showError(this.translationService.translate('suppliers.messages.statusUpdateError'), error)
      });
  }

  private upsertSupplier(savedSupplier: Supplier): void {
    this.suppliers.update((suppliers) => {
      const exists = suppliers.some((supplier) => supplier.id === savedSupplier.id);
      return exists
        ? suppliers.map((supplier) => (supplier.id === savedSupplier.id ? savedSupplier : supplier))
        : [savedSupplier, ...suppliers];
    });
  }

  private showError(summary: string, error: unknown): void {
    this.messageService.add({ severity: 'error', summary, detail: this.apiErrorService.getMessage(error) });
  }
}
