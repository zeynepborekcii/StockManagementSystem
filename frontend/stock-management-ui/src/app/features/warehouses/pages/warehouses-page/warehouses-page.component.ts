import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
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
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { WarehouseFormDialogComponent } from '../../components/warehouse-form-dialog/warehouse-form-dialog.component';
import { Warehouse } from '../../models/warehouse.model';
import { WarehouseUpsert } from '../../models/warehouse-upsert.model';
import { WarehousesApiService } from '../../services/warehouses-api.service';

type WarehouseStatusFilter = 'all' | 'active' | 'inactive';

@Component({
  selector: 'app-warehouses-page',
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
    WarehouseFormDialogComponent
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './warehouses-page.component.html',
  styleUrl: './warehouses-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class WarehousesPageComponent implements OnInit {
  private readonly warehousesApiService = inject(WarehousesApiService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly translationService = inject(TranslationService);

  readonly warehouses = signal<Warehouse[]>([]);
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly searchTerm = signal('');
  readonly statusFilter = signal<WarehouseStatusFilter>('active');
  readonly isFormVisible = signal(false);
  readonly selectedWarehouse = signal<Warehouse | null>(null);

  readonly warehousesView = computed(() =>
    this.warehouses()
      .filter((warehouse) => {
        const statusFilter = this.statusFilter();

        if (statusFilter === 'active') {
          return warehouse.isActive;
        }

        if (statusFilter === 'inactive') {
          return !warehouse.isActive;
        }

        return true;
      })
      .sort((first, second) => first.name.localeCompare(second.name))
  );

  readonly activeWarehouseCount = computed(() => this.warehouses().filter((warehouse) => warehouse.isActive).length);
  readonly passiveWarehouseCount = computed(() => this.warehouses().filter((warehouse) => !warehouse.isActive).length);
  readonly filteredWarehouseCount = computed(() => this.warehousesView().length);

  readonly statusOptions = computed(() => [
    { label: this.translationService.translate('warehouses.filters.allStatuses'), value: 'all' as WarehouseStatusFilter },
    { label: this.translationService.translate('common.status.active'), value: 'active' as WarehouseStatusFilter },
    { label: this.translationService.translate('common.status.inactive'), value: 'inactive' as WarehouseStatusFilter }
  ]);

  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('warehouses.table.pageReport', {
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

    this.warehousesApiService
      .getWarehouses()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (warehouses) => this.warehouses.set(warehouses),
        error: (error) => {
          this.showError(this.translationService.translate('warehouses.messages.loadError'), error);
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
    this.statusFilter.set('active');
    table.clear();
  }

  openCreateDialog(): void {
    this.selectedWarehouse.set(null);
    this.isFormVisible.set(true);
  }

  openEditDialog(warehouse: Warehouse): void {
    this.selectedWarehouse.set(warehouse);
    this.isFormVisible.set(true);
  }

  closeFormDialog(): void {
    this.isFormVisible.set(false);
    this.selectedWarehouse.set(null);
  }

  saveWarehouse(request: WarehouseUpsert): void {
    const currentWarehouse = this.selectedWarehouse();
    const saveRequest = currentWarehouse
      ? this.warehousesApiService.updateWarehouse(currentWarehouse.id, request)
      : this.warehousesApiService.createWarehouse(request);

    this.isSaving.set(true);

    saveRequest
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (savedWarehouse) => {
          this.upsertWarehouse(savedWarehouse);
          this.closeFormDialog();
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              currentWarehouse ? 'warehouses.messages.updatedTitle' : 'warehouses.messages.createdTitle'
            ),
            detail: this.translationService.translate('warehouses.messages.savedDetail', {
              name: savedWarehouse.name
            })
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('warehouses.messages.saveError'), error);
        }
      });
  }

  confirmDelete(warehouse: Warehouse): void {
    this.confirmationService.confirm({
      header: this.translationService.translate('warehouses.deleteDialog.header'),
      message: this.translationService.translate('warehouses.deleteDialog.message', { name: warehouse.name }),
      acceptLabel: this.translationService.translate('common.actions.delete'),
      rejectLabel: this.translationService.translate('common.buttons.cancel'),
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.warehousesApiService.deleteWarehouse(warehouse.id).subscribe({
          next: () => {
            this.warehouses.update((warehouses) => warehouses.filter((item) => item.id !== warehouse.id));
            this.messageService.add({
              severity: 'success',
              summary: this.translationService.translate('warehouses.messages.deletedTitle'),
              detail: this.translationService.translate('warehouses.messages.deletedDetail', {
                name: warehouse.name
              })
            });
          },
          error: (error) => {
            this.showError(this.translationService.translate('warehouses.messages.deleteError'), error);
          }
        });
      }
    });
  }

  toggleWarehouseStatus(warehouse: Warehouse): void {
    const nextStatus = !warehouse.isActive;

    this.isSaving.set(true);

    this.warehousesApiService
      .updateWarehouse(warehouse.id, {
        name: warehouse.name,
        code: warehouse.code,
        address: warehouse.address,
        description: warehouse.description,
        isActive: nextStatus
      })
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (savedWarehouse) => {
          this.upsertWarehouse(savedWarehouse);
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              nextStatus ? 'warehouses.messages.activatedTitle' : 'warehouses.messages.deactivatedTitle'
            ),
            detail: this.translationService.translate('warehouses.messages.statusUpdatedDetail', {
              name: savedWarehouse.name
            })
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('warehouses.messages.statusUpdateError'), error);
        }
      });
  }

  private upsertWarehouse(savedWarehouse: Warehouse): void {
    this.warehouses.update((warehouses) => {
      const existingIndex = warehouses.findIndex((warehouse) => warehouse.id === savedWarehouse.id);

      if (existingIndex === -1) {
        return [savedWarehouse, ...warehouses];
      }

      return warehouses.map((warehouse) => (warehouse.id === savedWarehouse.id ? savedWarehouse : warehouse));
    });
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
