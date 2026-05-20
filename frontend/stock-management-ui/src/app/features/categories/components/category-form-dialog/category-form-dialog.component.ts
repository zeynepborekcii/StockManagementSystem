import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { Category } from '../../models/category.model';
import { CategoryUpsert } from '../../models/category-upsert.model';

@Component({
  selector: 'app-category-form-dialog',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    DialogModule,
    ButtonModule,
    InputNumberModule,
    InputTextModule,
    TextareaModule,
    ToggleSwitchModule,
    BackButtonComponent,
    TranslatePipe
  ],
  templateUrl: './category-form-dialog.component.html',
  styleUrl: './category-form-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CategoryFormDialogComponent {
  private readonly formBuilder = inject(FormBuilder);
  private closeRequested = false;

  readonly visible = input.required<boolean>();
  readonly category = input<Category | null>(null);
  readonly saving = input<boolean>(false);

  readonly closed = output<void>();
  readonly submitted = output<CategoryUpsert>();

  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(1000)]],
    vatRate: [20, [Validators.required, Validators.min(0), Validators.max(100)]],
    isActive: [true, [Validators.required]]
  });

  constructor() {
    effect(() => {
      if (!this.visible()) {
        return;
      }

      this.closeRequested = false;

      const category = this.category();

      this.form.reset({
        name: category?.name ?? '',
        description: category?.description ?? '',
        vatRate: category?.vatRate ?? 20,
        isActive: category?.isActive ?? true
      });
    });
  }

  get title(): string {
    return this.category() ? 'categories.form.editTitle' : 'categories.form.createTitle';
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
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const rawValue = this.form.getRawValue();

    this.submitted.emit({
      name: rawValue.name.trim(),
      description: this.nullIfEmpty(rawValue.description),
      vatRate: rawValue.vatRate,
      isActive: rawValue.isActive
    });
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }
}
