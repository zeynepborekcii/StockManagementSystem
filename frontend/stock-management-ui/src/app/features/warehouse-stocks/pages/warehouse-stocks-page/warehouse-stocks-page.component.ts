import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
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
import { ROLE_NAMES } from '../../../../core/constants/roles';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { ProductDetailsDialogComponent } from '../../../products/components/product-details-dialog/product-details-dialog.component';
import { Category } from '../../../products/models/category.model';
import { ProductListItem } from '../../../products/models/product-list-item.model';
import { Product } from '../../../products/models/product.model';
import { WarehouseStock } from '../../../products/models/warehouse-stock.model';
import { CriticalStockListItem } from '../../models/critical-stock-list-item.model';
import { CriticalStocksApiService } from '../../services/critical-stocks-api.service';

@Component({
  selector: 'app-warehouse-stocks-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    InputTextModule,
    IconFieldModule,
    InputIconModule,
    SelectModule,
    TagModule,
    ToastModule,
    TooltipModule,
    BackButtonComponent,
    WarehouseAccessAlertComponent,
    TranslatePipe,
    ProductDetailsDialogComponent,
    DecimalPipe
  ],
  providers: [MessageService],
  templateUrl: './warehouse-stocks-page.component.html',
  styleUrl: './warehouse-stocks-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class WarehouseStocksPageComponent implements OnInit {
  private readonly criticalStocksApiService = inject(CriticalStocksApiService);
  private readonly messageService = inject(MessageService);
  private readonly router = inject(Router);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly authService = inject(AuthService);
  private readonly translationService = inject(TranslationService);

  readonly criticalStocks = signal<WarehouseStock[]>([]);
  readonly allWarehouseStocks = signal<WarehouseStock[]>([]);
  readonly products = signal<Product[]>([]);
  readonly categories = signal<Category[]>([]);

  readonly isLoading = signal(true);
  readonly searchTerm = signal('');
  readonly categoryFilter = signal<string | null>(null);
  readonly warehouseFilter = signal<string | null>(null);
  readonly detailsProduct = signal<ProductListItem | null>(null);
  readonly isWarehouseAccessBlocked = this.authService.isWarehouseAccessBlocked;
  readonly canCreatePurchaseRequests = computed(() => this.authService.hasAnyRole([ROLE_NAMES.admin, ROLE_NAMES.user]));
  readonly canPerformDirectTransfers = computed(() => this.authService.hasAnyRole([ROLE_NAMES.superAdmin]));

  readonly criticalStocksView = computed<CriticalStockListItem[]>(() => {
    const productsById = new Map(this.products().map((product) => [product.id, product]));
    const categoriesById = new Map(this.categories().map((category) => [category.id, category]));
    const selectedCategoryId = this.categoryFilter();
    const selectedWarehouseId = this.warehouseFilter();

    return this.criticalStocks()
      .map((stock) => {
        const product = productsById.get(stock.productId);
        const category = product ? categoriesById.get(product.categoryId) : null;

        return {
          id: stock.id,
          productId: stock.productId,
          productName: stock.productName ?? product?.name ?? this.translationService.translate('common.values.notSet'),
          sku: stock.productSku ?? product?.sku ?? '-',
          categoryName: category?.name ?? product?.categoryName ?? null,
          warehouseId: stock.warehouseId,
          warehouseName:
            stock.warehouseName ?? stock.warehouseCode ?? this.translationService.translate('common.values.notSet'),
          warehouseCode: stock.warehouseCode,
          quantityOnHand: stock.quantityOnHand,
          availableQuantity: stock.availableQuantity,
          criticalThreshold: product?.criticalStockLevel ?? null,
          isCritical: true
        };
      })
      .filter((item) => !selectedCategoryId || this.findProduct(item.productId)?.categoryId === selectedCategoryId)
      .filter((item) => !selectedWarehouseId || item.warehouseId === selectedWarehouseId)
      .sort((first, second) => {
        if (first.productName === second.productName) {
          return first.warehouseName.localeCompare(second.warehouseName);
        }

        return first.productName.localeCompare(second.productName);
      });
  });

  readonly impactedProductsCount = computed(() => new Set(this.criticalStocksView().map((item) => item.productId)).size);
  readonly impactedWarehousesCount = computed(
    () => new Set(this.criticalStocksView().map((item) => item.warehouseId)).size
  );
  readonly categoryOptions = computed(() => [
    { label: this.translationService.translate('products.filters.allCategories'), value: null as string | null },
    ...this.categories().map((category) => ({ label: category.name, value: category.id }))
  ]);
  readonly warehouseOptions = computed(() => [
    { label: this.translationService.translate('criticalStocks.filters.allWarehouses'), value: null as string | null },
    ...Array.from(
      new Map(
        this.criticalStocks().map((stock) => [
            stock.warehouseId,
            {
              label:
                stock.warehouseName ??
                stock.warehouseCode ??
                this.translationService.translate('common.values.notSet'),
              value: stock.warehouseId
            }
          ])
      ).values()
    )
  ]);
  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('criticalStocks.table.pageReport', {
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
      this.criticalStocks.set([]);
      this.allWarehouseStocks.set([]);
      this.products.set([]);
      this.categories.set([]);
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);

    forkJoin({
      criticalStocks: this.criticalStocksApiService.getCriticalWarehouseStocks(),
      allWarehouseStocks: this.criticalStocksApiService.getAllWarehouseStocks(),
      products: this.criticalStocksApiService.getProducts(),
      categories: this.criticalStocksApiService.getCategories()
    })
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: ({ criticalStocks, allWarehouseStocks, products, categories }) => {
          this.criticalStocks.set(criticalStocks);
          this.allWarehouseStocks.set(allWarehouseStocks);
          this.products.set(products);
          this.categories.set(categories.filter((category) => category.isActive));
        },
        error: (error) => {
          this.showError(this.translationService.translate('criticalStocks.messages.loadError'), error);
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
    this.categoryFilter.set(null);
    this.warehouseFilter.set(null);
    table.clear();
  }

  openPurchaseRequest(stock: CriticalStockListItem): void {
    if (!this.canCreatePurchaseRequests()) {
      return;
    }

    void this.router.navigate(['/replenishment/purchase'], {
      queryParams: this.buildReplenishmentQuery(stock)
    });
  }

  openTransferRequest(stock: CriticalStockListItem): void {
    if (!this.canPerformDirectTransfers()) {
      return;
    }

    void this.router.navigate(['/replenishment/transfer'], {
      queryParams: this.buildReplenishmentQuery(stock)
    });
  }

  openProductDetails(stock: CriticalStockListItem): void {
    const product = this.findProduct(stock.productId);

    if (!product) {
      this.messageService.add({
        severity: 'warn',
        summary: this.translationService.translate('criticalStocks.messages.productMissingTitle'),
        detail: this.translationService.translate('criticalStocks.messages.productMissingDetail')
      });
      return;
    }

    const productStocks = this.allWarehouseStocks().filter((item) => item.productId === product.id);
    const criticalWarehouseCount = productStocks.filter(
      (item) => item.quantityOnHand <= product.criticalStockLevel
    ).length;

    this.detailsProduct.set({
      ...product,
      warehouseCount: productStocks.length,
      lowestWarehouseQuantity:
        productStocks.length > 0 ? Math.min(...productStocks.map((item) => item.quantityOnHand)) : null,
      totalQuantityOnHand: productStocks.reduce((total, item) => total + item.quantityOnHand, 0),
      totalAvailableQuantity: productStocks.reduce((total, item) => total + item.availableQuantity, 0),
      criticalWarehouseCount,
      isCritical: criticalWarehouseCount > 0,
      stockBreakdownSummary: productStocks
        .slice()
        .sort((first, second) => second.availableQuantity - first.availableQuantity)
        .map((item) => ({
          warehouseId: item.warehouseId,
          warehouseName: item.warehouseName ?? item.warehouseCode ?? this.translationService.translate('common.values.notSet'),
          availableQuantity: item.availableQuantity
        }))
    });
  }

  closeDetails(): void {
    this.detailsProduct.set(null);
  }

  private buildReplenishmentQuery(stock: CriticalStockListItem): Record<string, string | number> {
    return {
      productId: stock.productId,
      productName: stock.productName,
      sku: stock.sku,
      warehouseId: stock.warehouseId,
      warehouseName: stock.warehouseName,
      quantityOnHand: stock.quantityOnHand,
      availableQuantity: stock.availableQuantity,
      criticalThreshold: stock.criticalThreshold ?? ''
    };
  }

  private findProduct(productId: string): Product | undefined {
    return this.products().find((product) => product.id === productId);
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
