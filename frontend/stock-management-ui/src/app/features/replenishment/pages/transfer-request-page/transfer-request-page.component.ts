import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize, forkJoin } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { WarehouseAccessAlertComponent } from '../../../../core/components/warehouse-access-alert/warehouse-access-alert.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { Product } from '../../../products/models/product.model';
import { WarehouseStock } from '../../../products/models/warehouse-stock.model';
import { TransferRequestCreate } from '../../models/transfer-request-create.model';
import { Warehouse } from '../../models/warehouse.model';
import { ReplenishmentApiService } from '../../services/replenishment-api.service';

interface TransferPageContext {
  productId: string | null;
  targetWarehouseId: string | null;
  sourceWarehouseId: string | null;
  targetQuantityOnHand: number | null;
  targetAvailableQuantity: number | null;
  sourceQuantityOnHand: number | null;
  sourceAvailableQuantity: number | null;
  criticalThreshold: number | null;
}

interface SourceWarehouseCandidate {
  warehouseId: string;
  warehouseName: string;
  warehouseCode: string;
  quantityOnHand: number;
  availableQuantity: number;
  canFulfillRequestedQuantity: boolean;
}

@Component({
  selector: 'app-transfer-request-page',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    ButtonModule,
    CardModule,
    InputNumberModule,
    SelectModule,
    TextareaModule,
    ToastModule,
    BackButtonComponent,
    WarehouseAccessAlertComponent,
    TranslatePipe,
    DecimalPipe
  ],
  providers: [MessageService],
  templateUrl: './transfer-request-page.component.html',
  styleUrl: './transfer-request-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TransferRequestPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder);
  private readonly replenishmentApiService = inject(ReplenishmentApiService);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly authService = inject(AuthService);
  private readonly translationService = inject(TranslationService);

  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly products = signal<Product[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly warehouseStocks = signal<WarehouseStock[]>([]);
  readonly selectedProductId = signal('');
  readonly selectedTargetWarehouseId = signal('');
  readonly selectedSourceWarehouseId = signal('');
  readonly requestedQuantity = signal(1);
  readonly queryContext = signal<TransferPageContext>({
    productId: null,
    targetWarehouseId: null,
    sourceWarehouseId: null,
    targetQuantityOnHand: null,
    targetAvailableQuantity: null,
    sourceQuantityOnHand: null,
    sourceAvailableQuantity: null,
    criticalThreshold: null
  });
  readonly isWarehouseAccessBlocked = this.authService.isWarehouseAccessBlocked;
  readonly isSuperAdmin = this.authService.isSuperAdmin;

  readonly form = this.formBuilder.nonNullable.group({
    productId: ['', [Validators.required]],
    targetWarehouseId: ['', [Validators.required]],
    sourceWarehouseId: ['', [Validators.required]],
    requestedQuantity: [1, [Validators.required, Validators.min(0.01)]],
    note: ['', [Validators.maxLength(1000)]]
  });

  readonly selectedProduct = computed(() =>
    this.products().find((product) => product.id === this.selectedProductId()) ?? null
  );
  readonly selectedTargetWarehouse = computed(() =>
    this.warehouses().find((warehouse) => warehouse.id === this.selectedTargetWarehouseId()) ?? null
  );
  readonly selectedSourceWarehouse = computed(() =>
    this.warehouses().find((warehouse) => warehouse.id === this.selectedSourceWarehouseId()) ?? null
  );

  readonly selectedTargetWarehouseStock = computed(() => {
    const productId = this.selectedProductId();
    const warehouseId = this.selectedTargetWarehouseId();

    if (!productId || !warehouseId) {
      return null;
    }

    return (
      this.warehouseStocks().find((stock) => stock.productId === productId && stock.warehouseId === warehouseId) ?? null
    );
  });

  readonly selectedSourceWarehouseStock = computed(() => {
    const productId = this.selectedProductId();
    const warehouseId = this.selectedSourceWarehouseId();

    if (!productId || !warehouseId) {
      return null;
    }

    return (
      this.warehouseStocks().find((stock) => stock.productId === productId && stock.warehouseId === warehouseId) ?? null
    );
  });

  readonly resolvedTargetQuantityOnHand = computed(
    () => this.selectedTargetWarehouseStock()?.quantityOnHand ?? this.queryContext().targetQuantityOnHand
  );
  readonly resolvedTargetAvailableQuantity = computed(
    () => this.selectedTargetWarehouseStock()?.availableQuantity ?? this.queryContext().targetAvailableQuantity
  );
  readonly resolvedSourceQuantityOnHand = computed(
    () => this.selectedSourceWarehouseStock()?.quantityOnHand ?? this.queryContext().sourceQuantityOnHand
  );
  readonly resolvedSourceAvailableQuantity = computed(
    () => this.selectedSourceWarehouseStock()?.availableQuantity ?? this.queryContext().sourceAvailableQuantity
  );
  readonly resolvedCriticalThreshold = computed(
    () => this.selectedProduct()?.criticalStockLevel ?? this.queryContext().criticalThreshold
  );

  readonly productOptions = computed(() =>
    this.products()
      .filter((product) => product.isActive)
      .map((product) => ({
        label: `${product.name} (${product.sku})`,
        value: product.id
      }))
  );

  readonly targetWarehouseOptions = computed(() =>
    this.warehouses()
      .filter((warehouse) => warehouse.isActive)
      .map((warehouse) => ({
        label: `${warehouse.name} (${warehouse.code})`,
        value: warehouse.id
      }))
  );

  readonly sourceWarehouseCandidates = computed(() => {
    const productId = this.selectedProductId();
    const targetWarehouseId = this.selectedTargetWarehouseId();
    const requestedQuantity = Math.max(this.requestedQuantity(), 0);
    const activeWarehouses = new Map(
      this.warehouses()
        .filter((warehouse) => warehouse.isActive)
        .map((warehouse) => [warehouse.id, warehouse])
    );

    if (!productId) {
      return [];
    }

    return Array.from(
      new Map(
        this.warehouseStocks()
          .filter((stock) => stock.productId === productId)
          .filter((stock) => stock.warehouseId !== targetWarehouseId)
          .filter((stock) => stock.availableQuantity > 0)
          .filter((stock) => activeWarehouses.has(stock.warehouseId))
          .map((stock) => {
            const warehouse = activeWarehouses.get(stock.warehouseId);

            return [
              stock.warehouseId,
              {
                warehouseId: stock.warehouseId,
                warehouseName:
                  warehouse?.name ?? stock.warehouseName ?? this.translationService.translate('common.values.notSet'),
                warehouseCode:
                  warehouse?.code ?? stock.warehouseCode ?? this.translationService.translate('common.values.notSet'),
                quantityOnHand: stock.quantityOnHand,
                availableQuantity: stock.availableQuantity,
                canFulfillRequestedQuantity: requestedQuantity <= 0 || stock.availableQuantity >= requestedQuantity
              } satisfies SourceWarehouseCandidate
            ];
          })
      ).values()
    )
      .sort((first, second) => {
        if (first.canFulfillRequestedQuantity !== second.canFulfillRequestedQuantity) {
          return Number(second.canFulfillRequestedQuantity) - Number(first.canFulfillRequestedQuantity);
        }

        return second.availableQuantity - first.availableQuantity;
      });
  });

  readonly sourceWarehouseOptions = computed(() =>
    this.sourceWarehouseCandidates().map((candidate) => ({
          label: `${candidate.warehouseName} (${candidate.warehouseCode}) - ${this.formatCount(candidate.availableQuantity)} ${this.translationService.translate('replenishment.transfer.context.availableStockSuffix')}`,
      value: candidate.warehouseId
    }))
  );

  constructor() {
    this.route.queryParamMap.subscribe((params) => {
      this.queryContext.set({
        productId: params.get('productId'),
        targetWarehouseId: params.get('warehouseId'),
        sourceWarehouseId: params.get('sourceWarehouseId'),
        targetQuantityOnHand: this.parseNumberParam(params.get('quantityOnHand')),
        targetAvailableQuantity: this.parseNumberParam(params.get('availableQuantity')),
        sourceQuantityOnHand: this.parseNumberParam(params.get('sourceQuantityOnHand')),
        sourceAvailableQuantity: this.parseNumberParam(params.get('sourceAvailableQuantity')),
        criticalThreshold: this.parseNumberParam(params.get('criticalThreshold'))
      });

      this.form.patchValue({
        productId: params.get('productId') ?? this.form.controls.productId.value,
        targetWarehouseId: params.get('warehouseId') ?? this.form.controls.targetWarehouseId.value,
        sourceWarehouseId: params.get('sourceWarehouseId') ?? this.form.controls.sourceWarehouseId.value
      });
    });

    this.form.controls.productId.valueChanges.subscribe((productId) => {
      this.selectedProductId.set(productId);
    });

    this.form.controls.targetWarehouseId.valueChanges.subscribe((targetWarehouseId) => {
      this.selectedTargetWarehouseId.set(targetWarehouseId);

      if (targetWarehouseId && targetWarehouseId === this.form.controls.sourceWarehouseId.value) {
        this.form.controls.sourceWarehouseId.setValue('');
      }
    });

    this.form.controls.sourceWarehouseId.valueChanges.subscribe((sourceWarehouseId) => {
      this.selectedSourceWarehouseId.set(sourceWarehouseId);
    });

    this.form.controls.requestedQuantity.valueChanges.subscribe((requestedQuantity) => {
      this.requestedQuantity.set(requestedQuantity);
    });

    effect(() => {
      const validSourceWarehouseIds = new Set(this.sourceWarehouseCandidates().map((candidate) => candidate.warehouseId));
      const selectedSourceWarehouseId = this.selectedSourceWarehouseId();

      if (selectedSourceWarehouseId && !validSourceWarehouseIds.has(selectedSourceWarehouseId)) {
        this.form.controls.sourceWarehouseId.setValue('');
      }
    });

    effect(() => {
      const sourceWarehouseCandidates = this.sourceWarehouseCandidates();

      if (
        sourceWarehouseCandidates.length === 1 &&
        !this.form.controls.sourceWarehouseId.value
      ) {
        this.form.controls.sourceWarehouseId.setValue(sourceWarehouseCandidates[0].warehouseId);
      }
    });

    this.loadData();
  }

  loadData(): void {
    if (!this.isSuperAdmin()) {
      this.products.set([]);
      this.warehouses.set([]);
      this.warehouseStocks.set([]);
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);

    forkJoin({
      products: this.replenishmentApiService.getProducts(),
      warehouses: this.replenishmentApiService.getWarehouses(),
      warehouseStocks: this.replenishmentApiService.getWarehouseStocks()
    })
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: ({ products, warehouses, warehouseStocks }) => {
          this.products.set(products);
          this.warehouses.set(warehouses);
          this.warehouseStocks.set(warehouseStocks);

          const queryContext = this.queryContext();
          this.form.patchValue({
            productId: queryContext.productId ?? this.form.controls.productId.value,
            targetWarehouseId: queryContext.targetWarehouseId ?? this.form.controls.targetWarehouseId.value,
            sourceWarehouseId: queryContext.sourceWarehouseId ?? this.form.controls.sourceWarehouseId.value
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('replenishment.transfer.messages.loadError'), error);
        }
      });
  }

  submit(): void {
    if (!this.isSuperAdmin()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const rawValue = this.form.getRawValue();

    if (rawValue.sourceWarehouseId === rawValue.targetWarehouseId) {
      this.messageService.add({
        severity: 'warn',
        summary: this.translationService.translate('replenishment.transfer.messages.invalidWarehousesTitle'),
        detail: this.translationService.translate('replenishment.transfer.messages.invalidWarehousesDetail')
      });
      return;
    }

    const selectedSourceWarehouse = this.sourceWarehouseCandidates().find(
      (candidate) => candidate.warehouseId === rawValue.sourceWarehouseId
    );

    if (!selectedSourceWarehouse) {
      this.messageService.add({
        severity: 'warn',
        summary: this.translationService.translate('replenishment.transfer.messages.invalidSourceWarehouseTitle'),
        detail: this.translationService.translate('replenishment.transfer.messages.invalidSourceWarehouseDetail')
      });
      return;
    }

    if (selectedSourceWarehouse.availableQuantity < rawValue.requestedQuantity) {
      this.messageService.add({
        severity: 'warn',
        summary: this.translationService.translate('replenishment.transfer.messages.insufficientSourceStockTitle'),
        detail: this.translationService.translate('replenishment.transfer.messages.insufficientSourceStockDetail')
      });
      return;
    }

    const request: TransferRequestCreate = {
      productId: rawValue.productId,
      targetWarehouseId: rawValue.targetWarehouseId,
      sourceWarehouseId: rawValue.sourceWarehouseId,
      requestedQuantity: rawValue.requestedQuantity,
      note: this.nullIfEmpty(rawValue.note)
    };

    this.isSaving.set(true);

    this.replenishmentApiService
      .executeDirectTransfer(request)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('replenishment.transfer.messages.createSuccessTitle'),
            detail: this.translationService.translate('replenishment.transfer.messages.createSuccessDetail')
          });

          this.form.patchValue({
            requestedQuantity: 1,
            note: ''
          });

          void this.router.navigate(['/replenishment']);
        },
        error: (error) => {
          this.showError(this.translationService.translate('replenishment.transfer.messages.createError'), error);
        }
      });
  }

  selectSourceWarehouse(warehouseId: string): void {
    this.form.controls.sourceWarehouseId.setValue(warehouseId);
  }

  formatCount(value: number | null | undefined): string {
    return this.formatWholeNumber(value ?? 0);
  }

  private parseNumberParam(value: string | null): number | null {
    if (value === null || value.trim().length === 0) {
      return null;
    }

    const parsedValue = Number(value);
    return Number.isNaN(parsedValue) ? null : parsedValue;
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }

  private formatWholeNumber(value: number): string {
    return new Intl.NumberFormat(this.translationService.currentLocale(), {
      maximumFractionDigits: 0
    }).format(Math.round(value));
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
