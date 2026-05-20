import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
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
import { PurchaseRequestCreate } from '../../models/purchase-request-create.model';
import { Warehouse } from '../../models/warehouse.model';
import { ReplenishmentApiService } from '../../services/replenishment-api.service';

interface PurchasePageContext {
  productId: string | null;
  warehouseId: string | null;
  quantityOnHand: number | null;
  availableQuantity: number | null;
  criticalThreshold: number | null;
}

@Component({
  selector: 'app-purchase-request-page',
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
  templateUrl: './purchase-request-page.component.html',
  styleUrl: './purchase-request-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class PurchaseRequestPageComponent {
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
  readonly queryContext = signal<PurchasePageContext>({
    productId: null,
    warehouseId: null,
    quantityOnHand: null,
    availableQuantity: null,
    criticalThreshold: null
  });
  readonly isWarehouseAccessBlocked = this.authService.isWarehouseAccessBlocked;

  readonly form = this.formBuilder.nonNullable.group({
    productId: ['', [Validators.required]],
    targetWarehouseId: ['', [Validators.required]],
    requestedQuantity: [1, [Validators.required, Validators.min(0.01)]],
    note: ['', [Validators.maxLength(1000)]]
  });

  readonly selectedProduct = computed(() =>
    this.products().find((product) => product.id === this.selectedProductId()) ?? null
  );
  readonly selectedWarehouse = computed(() =>
    this.warehouses().find((warehouse) => warehouse.id === this.selectedTargetWarehouseId()) ?? null
  );
  readonly selectedWarehouseStock = computed(() => {
    const productId = this.selectedProductId();
    const warehouseId = this.selectedTargetWarehouseId();

    if (!productId || !warehouseId) {
      return null;
    }

    return (
      this.warehouseStocks().find((stock) => stock.productId === productId && stock.warehouseId === warehouseId) ?? null
    );
  });

  readonly resolvedQuantityOnHand = computed(
    () => this.selectedWarehouseStock()?.quantityOnHand ?? this.queryContext().quantityOnHand
  );
  readonly resolvedAvailableQuantity = computed(
    () => this.selectedWarehouseStock()?.availableQuantity ?? this.queryContext().availableQuantity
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
  readonly warehouseOptions = computed(() =>
    this.warehouses()
      .filter((warehouse) => warehouse.isActive)
      .map((warehouse) => ({
        label: `${warehouse.name} (${warehouse.code})`,
        value: warehouse.id
      }))
  );

  constructor() {
    this.route.queryParamMap.subscribe((params) => {
      this.queryContext.set({
        productId: params.get('productId'),
        warehouseId: params.get('warehouseId'),
        quantityOnHand: this.parseNumberParam(params.get('quantityOnHand')),
        availableQuantity: this.parseNumberParam(params.get('availableQuantity')),
        criticalThreshold: this.parseNumberParam(params.get('criticalThreshold'))
      });

      this.form.patchValue({
        productId: params.get('productId') ?? this.form.controls.productId.value,
        targetWarehouseId: params.get('warehouseId') ?? this.form.controls.targetWarehouseId.value
      });

      this.selectedProductId.set(this.form.controls.productId.value);
      this.selectedTargetWarehouseId.set(this.form.controls.targetWarehouseId.value);
    });

    this.form.controls.productId.valueChanges.subscribe((productId) => {
      this.selectedProductId.set(productId);
    });

    this.form.controls.targetWarehouseId.valueChanges.subscribe((targetWarehouseId) => {
      this.selectedTargetWarehouseId.set(targetWarehouseId);
    });

    this.loadData();
  }

  loadData(): void {
    if (this.isWarehouseAccessBlocked()) {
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
            targetWarehouseId: queryContext.warehouseId ?? this.form.controls.targetWarehouseId.value
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('replenishment.purchase.messages.loadError'), error);
        }
      });
  }

  submit(): void {
    if (this.isWarehouseAccessBlocked()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const rawValue = this.form.getRawValue();
    const request: PurchaseRequestCreate = {
      productId: rawValue.productId,
      targetWarehouseId: rawValue.targetWarehouseId,
      requestedQuantity: rawValue.requestedQuantity,
      supplierId: null,
      note: this.nullIfEmpty(rawValue.note)
    };

    this.isSaving.set(true);

    this.replenishmentApiService
      .createPurchaseRequest(request)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('replenishment.purchase.messages.createSuccessTitle'),
            detail: this.translationService.translate('replenishment.purchase.messages.createSuccessDetail')
          });

          this.form.patchValue({
            requestedQuantity: 1,
            note: ''
          });

          void this.router.navigate(['/replenishment']);
        },
        error: (error) => {
          this.showError(this.translationService.translate('replenishment.purchase.messages.createError'), error);
        }
      });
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
