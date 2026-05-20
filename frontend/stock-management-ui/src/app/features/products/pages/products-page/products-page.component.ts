import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, forkJoin, switchMap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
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
import { ProductDetailsDialogComponent } from '../../components/product-details-dialog/product-details-dialog.component';
import { ProductFormDialogComponent, ProductFormSubmission } from '../../components/product-form-dialog/product-form-dialog.component';
import { Category } from '../../models/category.model';
import { ProductListItem } from '../../models/product-list-item.model';
import { Product } from '../../models/product.model';
import { WarehouseStock } from '../../models/warehouse-stock.model';
import { ProductsApiService } from '../../services/products-api.service';

type ProductsViewMode = 'table' | 'grid';

@Component({
  selector: 'app-products-page',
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
    ConfirmDialogModule,
    TooltipModule,
    BackButtonComponent,
    WarehouseAccessAlertComponent,
    TranslatePipe,
    ProductFormDialogComponent,
    ProductDetailsDialogComponent,
    CurrencyPipe,
    DecimalPipe
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './products-page.component.html',
  styleUrl: './products-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ProductsPageComponent implements OnInit {
  private readonly productsApiService = inject(ProductsApiService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly router = inject(Router);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly authService = inject(AuthService);
  private readonly translationService = inject(TranslationService);

  readonly products = signal<Product[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly warehouseStocks = signal<WarehouseStock[]>([]);

  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly categoryFilter = signal<string | null>(null);
  readonly searchTerm = signal('');
  readonly viewMode = signal<ProductsViewMode>('table');

  readonly isFormVisible = signal(false);
  readonly selectedProduct = signal<Product | null>(null);
  readonly detailsProduct = signal<ProductListItem | null>(null);
  readonly isWarehouseAccessBlocked = this.authService.isWarehouseAccessBlocked;
  readonly canManageProductCatalog = computed(() => this.authService.hasAnyRole([ROLE_NAMES.superAdmin]));
  readonly canCreatePurchaseRequests = computed(() => this.authService.hasAnyRole([ROLE_NAMES.admin, ROLE_NAMES.user]));
  readonly canPerformDirectTransfers = computed(() => this.authService.hasAnyRole([ROLE_NAMES.superAdmin]));

  readonly productsView = computed<ProductListItem[]>(() => {
    const categoryFilter = this.categoryFilter();
    const products = this.products();
    const warehouseStocks = this.warehouseStocks();

    return products
      .filter((product) => !categoryFilter || product.categoryId === categoryFilter)
      .map((product) => this.mapProductListItem(product, warehouseStocks))
      .sort((first, second) => first.name.localeCompare(second.name));
  });
  readonly filteredProducts = computed<ProductListItem[]>(() => {
    const locale = this.translationService.currentLanguage() === 'tr' ? 'tr-TR' : 'en-US';
    const searchTerm = this.searchTerm().trim().toLocaleLowerCase(locale);

    if (!searchTerm) {
      return this.productsView();
    }

    return this.productsView().filter((product) => {
      const haystack = [
        product.name,
        product.sku,
        product.categoryName,
        product.brand,
        product.barcode
      ]
        .filter(Boolean)
        .join(' ')
        .toLocaleLowerCase(locale);

      return haystack.includes(searchTerm);
    });
  });

  readonly activeProductCount = computed(() => this.products().filter((product) => product.isActive).length);
  readonly criticalProductCount = computed(() => this.productsView().filter((product) => product.isCritical).length);
  readonly filteredProductCount = computed(() => this.filteredProducts().length);

  readonly categoryOptions = computed(() => [
    { label: this.translationService.translate('products.filters.allCategories'), value: null as string | null },
    ...this.categories().map((category) => ({ label: category.name, value: category.id }))
  ]);

  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('common.table.pageReport', {
      first: '{first}',
      last: '{last}',
      totalRecords: '{totalRecords}'
    })
  );
  readonly currencyLocale = computed(() => (this.translationService.currentLanguage() === 'tr' ? 'tr-TR' : 'en-US'));

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    if (this.isWarehouseAccessBlocked()) {
      this.products.set([]);
      this.categories.set([]);
      this.warehouseStocks.set([]);
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);

    this.productsApiService
      .getProducts()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (products) => {
          this.products.set(products);
          this.loadSupportingData();
        },
        error: (error) => {
          this.showError(this.translationService.translate('products.messages.loadError'), error);
        }
      });
  }

  private loadSupportingData(): void {
    forkJoin({
      categories: this.productsApiService.getCategories(),
      warehouseStocks: this.productsApiService.getWarehouseStocks()
    }).subscribe({
      next: ({ categories, warehouseStocks }) => {
        this.categories.set(categories.filter((category) => category.isActive));
        this.warehouseStocks.set(warehouseStocks);
      },
      error: () => {
        this.categories.set([]);
        this.warehouseStocks.set([]);
      }
    });
  }

  applyGlobalFilter(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchTerm.set(value);
  }

  clearFilters(): void {
    this.categoryFilter.set(null);
    this.searchTerm.set('');
  }

  openCreateDialog(): void {
    if (!this.canManageProductCatalog()) {
      return;
    }

    this.selectedProduct.set(null);
    this.isFormVisible.set(true);
  }

  openEditDialog(product: Product): void {
    if (!this.canManageProductCatalog()) {
      return;
    }

    this.selectedProduct.set(product);
    this.isFormVisible.set(true);
  }

  closeFormDialog(): void {
    this.isFormVisible.set(false);
    this.selectedProduct.set(null);
  }

  saveProduct(submission: ProductFormSubmission): void {
    const currentProduct = this.selectedProduct();
    const saveRequest = currentProduct
      ? this.productsApiService.updateProduct(currentProduct.id, submission.product)
      : this.productsApiService.createProduct(submission.product);

    this.isSaving.set(true);

    saveRequest
      .pipe(
        switchMap((savedProduct) =>
          submission.imageFile
            ? this.productsApiService.uploadProductImage(savedProduct.id, submission.imageFile)
            : [savedProduct]
        ),
        finalize(() => this.isSaving.set(false))
      )
      .subscribe({
        next: (savedProduct) => {
          this.upsertProduct(savedProduct);
          this.closeFormDialog();
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              currentProduct ? 'products.messages.updatedTitle' : 'products.messages.createdTitle'
            ),
            detail: this.translationService.translate('products.messages.savedDetail', {
              name: savedProduct.name
            })
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('products.messages.saveError'), error);
        }
      });
  }

  openDetails(product: ProductListItem): void {
    this.detailsProduct.set(product);
  }

  closeDetails(): void {
    this.detailsProduct.set(null);
  }

  confirmDelete(product: Product): void {
    if (!this.canManageProductCatalog()) {
      return;
    }

    this.confirmationService.confirm({
      header: this.translationService.translate('products.deleteDialog.header'),
      message: this.translationService.translate('products.deleteDialog.message', { name: product.name }),
      acceptLabel: this.translationService.translate('common.actions.delete'),
      rejectLabel: this.translationService.translate('common.buttons.cancel'),
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.productsApiService.deleteProduct(product.id).subscribe({
          next: () => {
            this.products.update((products) => products.filter((item) => item.id !== product.id));
            this.warehouseStocks.update((stocks) => stocks.filter((stock) => stock.productId !== product.id));
            this.messageService.add({
              severity: 'success',
              summary: this.translationService.translate('products.messages.deletedTitle'),
              detail: this.translationService.translate('products.messages.deletedDetail', {
                name: product.name
              })
            });
          },
          error: (error) => {
            this.showError(this.translationService.translate('products.messages.deleteError'), error);
          }
        });
      }
    });
  }

  openPurchaseRequest(product: ProductListItem): void {
    if (!this.canCreatePurchaseRequests()) {
      return;
    }

    void this.router.navigate(['/replenishment/purchase'], {
      queryParams: {
        productId: product.id
      }
    });
  }

  openTransferRequest(product: ProductListItem): void {
    if (!this.canPerformDirectTransfers()) {
      return;
    }

    void this.router.navigate(['/replenishment/transfer'], {
      queryParams: {
        productId: product.id
      }
    });
  }

  private upsertProduct(savedProduct: Product): void {
    this.products.update((products) => {
      const existingIndex = products.findIndex((product) => product.id === savedProduct.id);

      if (existingIndex === -1) {
        return [savedProduct, ...products];
      }

      return products.map((product) => (product.id === savedProduct.id ? savedProduct : product));
    });
  }

  private mapProductListItem(product: Product, warehouseStocks: WarehouseStock[]): ProductListItem {
    const stocks = warehouseStocks.filter((stock) => stock.productId === product.id);
    const lowestWarehouseQuantity = stocks.length > 0 ? Math.min(...stocks.map((stock) => stock.quantityOnHand)) : null;
    const criticalWarehouseCount = stocks.filter(
      (stock) => stock.quantityOnHand <= product.criticalStockLevel
    ).length;
    const totalQuantityOnHand = stocks.reduce((total, stock) => total + stock.quantityOnHand, 0);
    const totalAvailableQuantity = stocks.reduce((total, stock) => total + stock.availableQuantity, 0);

    return {
      ...product,
      warehouseCount: stocks.length,
      lowestWarehouseQuantity,
      totalQuantityOnHand,
      totalAvailableQuantity,
      criticalWarehouseCount,
      isCritical: criticalWarehouseCount > 0,
      stockBreakdownSummary: stocks
        .slice()
        .sort((first, second) => second.availableQuantity - first.availableQuantity)
        .map((stock) => ({
          warehouseId: stock.warehouseId,
          warehouseName: stock.warehouseName ?? stock.warehouseCode ?? this.translationService.translate('common.values.notSet'),
          availableQuantity: stock.availableQuantity
        }))
    };
  }

  getStockBreakdownPreview(product: ProductListItem): string[] {
    return product.stockBreakdownSummary
      .slice(0, 2)
      .map((stock) => `${stock.warehouseName}: ${this.formatCount(stock.availableQuantity)}`);
  }

  private formatCount(value: number): string {
    return new Intl.NumberFormat(this.currencyLocale(), {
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
