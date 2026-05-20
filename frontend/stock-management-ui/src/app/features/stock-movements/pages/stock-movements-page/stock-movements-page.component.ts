import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize, forkJoin } from 'rxjs';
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
import { WarehouseAccessAlertComponent } from '../../../../core/components/warehouse-access-alert/warehouse-access-alert.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { Customer } from '../../../customers/models/customer.model';
import { Product } from '../../../products/models/product.model';
import { Supplier } from '../../../suppliers/models/supplier.model';
import { Warehouse } from '../../../warehouses/models/warehouse.model';
import { StockOperationDialogComponent, StockOperationKind } from '../../components/stock-operation-dialog/stock-operation-dialog.component';
import { StockMovement } from '../../models/stock-movement.model';
import { StockOperationRequest } from '../../models/stock-operation-request.model';
import { StockMovementsApiService } from '../../services/stock-movements-api.service';

type MovementFilter = 'all' | number;
type StockOperationTypeValue = 0 | 1 | 2;

const STOCK_OPERATION_TYPE = {
  other: 0 as StockOperationTypeValue,
  purchase: 1 as StockOperationTypeValue,
  sales: 2 as StockOperationTypeValue
};

@Component({
  selector: 'app-stock-movements-page',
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
    WarehouseAccessAlertComponent,
    TranslatePipe,
    LocalizedDatePipe,
    DecimalPipe,
    StockOperationDialogComponent
  ],
  providers: [MessageService],
  templateUrl: './stock-movements-page.component.html',
  styleUrl: './stock-movements-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class StockMovementsPageComponent implements OnInit {
  private readonly stockMovementsApiService = inject(StockMovementsApiService);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly authService = inject(AuthService);
  private readonly translationService = inject(TranslationService);

  readonly stockMovements = signal<StockMovement[]>([]);
  readonly products = signal<Product[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly customers = signal<Customer[]>([]);
  readonly suppliers = signal<Supplier[]>([]);

  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly searchTerm = signal('');
  readonly productFilter = signal<string | null>(null);
  readonly warehouseFilter = signal<string | null>(null);
  readonly movementTypeFilter = signal<MovementFilter>('all');
  readonly operationDialog = signal<StockOperationKind | null>(null);
  readonly isWarehouseAccessBlocked = this.authService.isWarehouseAccessBlocked;

  readonly movementsView = computed(() =>
    this.stockMovements()
      .filter((movement) => !this.productFilter() || movement.productId === this.productFilter())
      .filter((movement) => !this.warehouseFilter() || movement.warehouseId === this.warehouseFilter())
      .filter((movement) => this.movementTypeFilter() === 'all' || movement.movementType === this.movementTypeFilter())
      .sort((first, second) => Date.parse(second.timestampUtc) - Date.parse(first.timestampUtc))
  );

  readonly inboundCount = computed(
    () => this.stockMovements().filter((movement) => movement.movementType === 1).length
  );
  readonly outboundCount = computed(
    () => this.stockMovements().filter((movement) => movement.movementType === 2).length
  );
  readonly filteredMovementCount = computed(() => this.movementsView().length);

  readonly productOptions = computed(() => [
    { label: this.translationService.translate('stockMovements.filters.allProducts'), value: null as string | null },
    ...this.products().map((product) => ({ label: product.name, value: product.id }))
  ]);

  readonly warehouseOptions = computed(() => [
    { label: this.translationService.translate('stockMovements.filters.allWarehouses'), value: null as string | null },
    ...this.warehouses()
      .filter((warehouse) => warehouse.isActive)
      .map((warehouse) => ({ label: warehouse.name, value: warehouse.id }))
  ]);

  readonly movementTypeOptions = computed(() => [
    { label: this.translationService.translate('stockMovements.filters.allMovementTypes'), value: 'all' as MovementFilter },
    ...[
      1, 2, 3, 4, 5, 6, 7, 8
    ].map((value) => ({
      label: this.translateMovementType(value),
      value
    }))
  ]);

  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('stockMovements.table.pageReport', {
      first: '{first}',
      last: '{last}',
      totalRecords: '{totalRecords}'
    })
  );

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    if (this.isWarehouseAccessBlocked()) {
      this.stockMovements.set([]);
      this.products.set([]);
      this.warehouses.set([]);
      this.customers.set([]);
      this.suppliers.set([]);
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);

    forkJoin({
      stockMovements: this.stockMovementsApiService.getStockMovements(),
      products: this.stockMovementsApiService.getProducts(),
      warehouses: this.stockMovementsApiService.getWarehouses(),
      customers: this.stockMovementsApiService.getCustomers(),
      suppliers: this.stockMovementsApiService.getSuppliers()
    })
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: ({ stockMovements, products, warehouses, customers, suppliers }) => {
          this.stockMovements.set(stockMovements);
          this.products.set(products);
          this.warehouses.set(warehouses);
          this.customers.set(customers);
          this.suppliers.set(suppliers);
        },
        error: (error) => {
          this.showError(this.translationService.translate('stockMovements.messages.loadError'), error);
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
    this.productFilter.set(null);
    this.warehouseFilter.set(null);
    this.movementTypeFilter.set('all');
    table.clear();
  }

  openStockInDialog(): void {
    if (this.isWarehouseAccessBlocked()) {
      return;
    }

    this.operationDialog.set('in');
  }

  openStockOutDialog(): void {
    if (this.isWarehouseAccessBlocked()) {
      return;
    }

    this.operationDialog.set('out');
  }

  closeOperationDialog(): void {
    this.operationDialog.set(null);
  }

  submitOperation(request: StockOperationRequest): void {
    const operation = this.operationDialog();

    if (!operation) {
      return;
    }

    const operationRequest =
      operation === 'in'
        ? this.stockMovementsApiService.stockIn(request)
        : this.stockMovementsApiService.stockOut(request);

    this.isSaving.set(true);

    operationRequest
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.loadData();
          this.closeOperationDialog();
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              operation === 'in'
                ? 'stockMovements.messages.stockInSuccessTitle'
                : 'stockMovements.messages.stockOutSuccessTitle'
            ),
            detail: this.translationService.translate('stockMovements.messages.operationSuccessDetail')
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('stockMovements.messages.saveError'), error);
        }
      });
  }

  translateMovementType(value: number): string {
    const mapping: Record<number, string> = {
      1: 'dashboard.movementTypes.inbound',
      2: 'dashboard.movementTypes.outbound',
      3: 'dashboard.movementTypes.transferIn',
      4: 'dashboard.movementTypes.transferOut',
      5: 'dashboard.movementTypes.adjustmentIncrease',
      6: 'dashboard.movementTypes.adjustmentDecrease',
      7: 'dashboard.movementTypes.returnFromSupplier',
      8: 'dashboard.movementTypes.returnToSupplier'
    };

    return this.translationService.translate(mapping[value] ?? 'common.values.notSet');
  }

  getMovementSeverity(value: number): 'success' | 'danger' | 'info' | 'warn' | 'secondary' {
    if (value === 1) {
      return 'success';
    }

    if (value === 2) {
      return 'danger';
    }

    if (value === 3 || value === 4) {
      return 'info';
    }

    if (value === 5 || value === 6) {
      return 'warn';
    }

    return 'secondary';
  }

  getRelatedPartyName(movement: StockMovement): string {
    const operationType = this.normalizeOperationType(movement.operationType);

    if (operationType === STOCK_OPERATION_TYPE.sales) {
      return movement.customerName || this.translationService.translate('common.values.notSet');
    }

    if (operationType === STOCK_OPERATION_TYPE.purchase) {
      return movement.supplierName || this.translationService.translate('common.values.notSet');
    }

    return '-';
  }

  getRelatedPartyType(movement: StockMovement): string {
    const operationType = this.normalizeOperationType(movement.operationType);

    if (operationType === STOCK_OPERATION_TYPE.sales) {
      return this.translationService.translate('stockMovements.relatedParty.customer');
    }

    if (operationType === STOCK_OPERATION_TYPE.purchase) {
      return this.translationService.translate('stockMovements.relatedParty.supplier');
    }

    return this.translationService.translate('stockMovements.relatedParty.none');
  }

  private normalizeOperationType(value: unknown): StockOperationTypeValue {
    if (typeof value === 'string') {
      const normalizedValue = value.trim().toLowerCase();

      if (normalizedValue === 'purchase') {
        return STOCK_OPERATION_TYPE.purchase;
      }

      if (normalizedValue === 'sales') {
        return STOCK_OPERATION_TYPE.sales;
      }

      if (normalizedValue === 'other') {
        return STOCK_OPERATION_TYPE.other;
      }
    }

    const numericValue = Number(value);

    return numericValue === STOCK_OPERATION_TYPE.purchase || numericValue === STOCK_OPERATION_TYPE.sales
      ? numericValue
      : STOCK_OPERATION_TYPE.other;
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
