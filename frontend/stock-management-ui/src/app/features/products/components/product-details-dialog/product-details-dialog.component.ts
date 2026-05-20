import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { TranslationService } from '../../../../core/services/translation.service';
import { ProductListItem } from '../../models/product-list-item.model';
import { WarehouseStock } from '../../models/warehouse-stock.model';

@Component({
  selector: 'app-product-details-dialog',
  standalone: true,
  imports: [CommonModule, DialogModule, ButtonModule, TagModule, BackButtonComponent, CurrencyPipe, DecimalPipe, TranslatePipe, LocalizedDatePipe],
  templateUrl: './product-details-dialog.component.html',
  styleUrl: './product-details-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ProductDetailsDialogComponent {
  private closeRequested = false;
  private readonly translationService = inject(TranslationService);

  readonly visible = input.required<boolean>();
  readonly product = input<ProductListItem | null>(null);
  readonly warehouseStocks = input<WarehouseStock[]>([]);

  readonly closed = output<void>();
  readonly currencyLocale = computed(() => (this.translationService.currentLanguage() === 'tr' ? 'tr-TR' : 'en-US'));
  readonly currencyCode = 'TRY';
  readonly stockBreakdown = computed(() => {
    const product = this.product();

    if (!product) {
      return [];
    }

    return this.warehouseStocks()
      .filter((stock) => stock.productId === product.id)
      .sort((first, second) => {
        const quantityDifference = second.availableQuantity - first.availableQuantity;
        return quantityDifference !== 0 ? quantityDifference : (first.warehouseName ?? '').localeCompare(second.warehouseName ?? '');
      });
  });

  constructor() {
    effect(() => {
      if (this.visible()) {
        this.closeRequested = false;
      }
    });
  }

  handleVisibleChange(nextVisible: boolean): void {
    if (!nextVisible) {
      this.close();
    }
  }

  handleHide(): void {
    if (!this.closeRequested) {
      this.close();
    }
  }

  close(): void {
    if (this.closeRequested) {
      return;
    }

    this.closeRequested = true;
    this.closed.emit();
  }

  getDisplayValue(value: string | null): string {
    return value?.trim() || this.translationService.translate('common.values.notSet');
  }
}
