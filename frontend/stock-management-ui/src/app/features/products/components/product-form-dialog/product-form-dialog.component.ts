import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, output } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { Category } from '../../models/category.model';
import { Product } from '../../models/product.model';
import { ProductUpsert } from '../../models/product-upsert.model';

export interface ProductFormSubmission {
  product: ProductUpsert;
  imageFile: File | null;
}

@Component({
  selector: 'app-product-form-dialog',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    DialogModule,
    ButtonModule,
    InputTextModule,
    InputNumberModule,
    SelectModule,
    TextareaModule,
    ToggleSwitchModule,
    BackButtonComponent,
    TranslatePipe
  ],
  templateUrl: './product-form-dialog.component.html',
  styleUrl: './product-form-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ProductFormDialogComponent {
  private static readonly AllowedImageTypes = ['image/jpeg', 'image/png', 'image/webp'];
  private static readonly MaxImageSizeInBytes = 5 * 1024 * 1024;

  private readonly formBuilder = inject(FormBuilder);
  private closeRequested = false;
  private initializedStateKey: string | null = null;
  private objectPreviewUrl: string | null = null;

  readonly visible = input.required<boolean>();
  readonly categories = input.required<Category[]>();
  readonly product = input<Product | null>(null);
  readonly saving = input<boolean>(false);

  readonly closed = output<void>();
  readonly submitted = output<ProductFormSubmission>();
  readonly formId = 'product-form-dialog-form';
  readonly maxImageSizeInMegabytes = 5;

  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    categoryId: ['', [Validators.required]],
    sku: ['', [Validators.required, Validators.maxLength(100)]],
    criticalStockLevel: [10, [Validators.required, Validators.min(0)]],
    unitPrice: [0, [Validators.required, Validators.min(0)]],
    isActive: [true, [Validators.required]],
    barcode: ['', [Validators.maxLength(100)]],
    description: ['', [Validators.maxLength(1000)]],
    brand: ['', [Validators.maxLength(100)]],
    color: ['', [Validators.maxLength(100)]],
    size: ['', [Validators.maxLength(100)]],
    dimension: ['', [Validators.maxLength(100)]],
    imageUrl: ['', [Validators.maxLength(1000), httpImageUrlValidator]],
    note: ['', [Validators.maxLength(1000)]]
  });

  selectedImageFile: File | null = null;
  imagePreviewUrl = '';
  imageError = '';

  constructor() {
    effect(() => {
      const product = this.product();

      if (!this.visible()) {
        this.initializedStateKey = null;
        return;
      }

      this.closeRequested = false;
      const stateKey = product?.id ?? '__create__';

      if (this.initializedStateKey === stateKey) {
        return;
      }

      this.initializedStateKey = stateKey;

      if (!product) {
        this.form.reset({
          name: '',
          categoryId: '',
          sku: '',
          criticalStockLevel: 10,
          unitPrice: 0,
          isActive: true,
          barcode: '',
          description: '',
          brand: '',
          color: '',
          size: '',
          dimension: '',
          imageUrl: '',
          note: ''
        });
        this.resetImageState('');

        return;
      }

      this.form.reset({
        name: product.name,
        categoryId: product.categoryId,
        sku: product.sku,
        criticalStockLevel: product.criticalStockLevel,
        unitPrice: product.unitPrice,
        isActive: product.isActive,
        barcode: product.barcode ?? '',
        description: product.description ?? '',
        brand: product.brand ?? '',
        color: product.color ?? '',
        size: product.size ?? '',
        dimension: product.dimension ?? '',
        imageUrl: product.imageUrl ?? '',
        note: product.note ?? ''
      });
      this.resetImageState(product.imageUrl ?? '');
    });
  }

  get title(): string {
    return this.product() ? 'products.form.editTitle' : 'products.form.createTitle';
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

  save(): void {
    if (this.form.invalid || this.imageError) {
      this.form.markAllAsTouched();
      return;
    }

    const rawValue = this.form.getRawValue();

    this.submitted.emit({
      product: {
        name: rawValue.name.trim(),
        categoryId: rawValue.categoryId,
        sku: rawValue.sku.trim(),
        criticalStockLevel: rawValue.criticalStockLevel,
        unitPrice: rawValue.unitPrice,
        isActive: rawValue.isActive,
        barcode: this.nullIfEmpty(rawValue.barcode),
        description: this.nullIfEmpty(rawValue.description),
        brand: this.nullIfEmpty(rawValue.brand),
        color: this.nullIfEmpty(rawValue.color),
        size: this.nullIfEmpty(rawValue.size),
        dimension: this.nullIfEmpty(rawValue.dimension),
        imageUrl: this.selectedImageFile ? this.product()?.imageUrl ?? null : this.nullIfEmpty(rawValue.imageUrl),
        note: this.nullIfEmpty(rawValue.note)
      },
      imageFile: this.selectedImageFile
    });
  }

  handleImageFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;

    if (!file) {
      this.selectedImageFile = null;
      this.updatePreviewFromUrl();
      return;
    }

    if (!ProductFormDialogComponent.AllowedImageTypes.includes(file.type) || file.size > ProductFormDialogComponent.MaxImageSizeInBytes) {
      this.selectedImageFile = null;
      this.imageError = 'products.validation.invalidImageFile';
      this.revokeObjectPreviewUrl();
      this.imagePreviewUrl = this.form.controls.imageUrl.value.trim();
      input.value = '';
      return;
    }

    this.selectedImageFile = file;
    this.imageError = '';
    this.form.controls.imageUrl.setValue('');
    this.revokeObjectPreviewUrl();
    this.objectPreviewUrl = URL.createObjectURL(file);
    this.imagePreviewUrl = this.objectPreviewUrl;
  }

  handleImageUrlInput(): void {
    this.selectedImageFile = null;
    this.revokeObjectPreviewUrl();
    this.imageError = '';
    this.updatePreviewFromUrl();
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }

  private resetImageState(imageUrl: string): void {
    this.selectedImageFile = null;
    this.imageError = '';
    this.revokeObjectPreviewUrl();
    this.imagePreviewUrl = imageUrl;
  }

  private updatePreviewFromUrl(): void {
    const imageUrl = this.form.controls.imageUrl.value.trim();
    this.imagePreviewUrl = imageUrl;
  }

  private revokeObjectPreviewUrl(): void {
    if (this.objectPreviewUrl) {
      URL.revokeObjectURL(this.objectPreviewUrl);
      this.objectPreviewUrl = null;
    }
  }
}

function httpImageUrlValidator(control: AbstractControl): ValidationErrors | null {
  const value = String(control.value ?? '').trim();

  if (!value) {
    return null;
  }

  return /^https?:\/\/.+/i.test(value) ? null : { imageUrlProtocol: true };
}
