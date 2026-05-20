import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { Warehouse } from '../../models/warehouse.model';
import { WarehouseUpsert } from '../../models/warehouse-upsert.model';

@Component({
  selector: 'app-warehouse-form-dialog',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    DialogModule,
    ButtonModule,
    InputTextModule,
    TextareaModule,
    ToggleSwitchModule,
    BackButtonComponent,
    TranslatePipe
  ],
  templateUrl: './warehouse-form-dialog.component.html',
  styleUrl: './warehouse-form-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class WarehouseFormDialogComponent {
  private readonly formBuilder = inject(FormBuilder);
  private closeRequested = false;

  readonly visible = input.required<boolean>();
  readonly warehouse = input<Warehouse | null>(null);
  readonly existingWarehouses = input<Warehouse[]>([]);
  readonly saving = input<boolean>(false);

  readonly closed = output<void>();
  readonly submitted = output<WarehouseUpsert>();

  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    code: ['', [Validators.required, Validators.maxLength(50)]],
    address: ['', [Validators.maxLength(500)]],
    description: ['', [Validators.maxLength(500)]],
    isActive: [true, [Validators.required]]
  });

  constructor() {
    effect(() => {
      if (!this.visible()) {
        return;
      }

      this.closeRequested = false;

      const warehouse = this.warehouse();

      this.form.reset({
        name: warehouse?.name ?? '',
        code: warehouse?.code ?? '',
        address: warehouse?.address ?? '',
        description: warehouse?.description ?? '',
        isActive: warehouse?.isActive ?? true
      });
    });
  }

  get title(): string {
    return this.warehouse() ? 'warehouses.form.editTitle' : 'warehouses.form.createTitle';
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
    const currentWarehouseId = this.warehouse()?.id ?? null;
    const normalizedName = rawValue.name.trim().toLocaleLowerCase('tr-TR');
    const normalizedCode = rawValue.code.trim().toLocaleLowerCase('tr-TR');
    const duplicateWarehouse = this.existingWarehouses().find(
      (warehouse) => warehouse.id !== currentWarehouseId && warehouse.name.trim().toLocaleLowerCase('tr-TR') === normalizedName
    );
    const duplicateCodeWarehouse = this.existingWarehouses().find(
      (warehouse) => warehouse.id !== currentWarehouseId && warehouse.code.trim().toLocaleLowerCase('tr-TR') === normalizedCode
    );

    if (duplicateWarehouse) {
      this.form.controls.name.setErrors({ duplicate: true });
    }

    if (duplicateCodeWarehouse) {
      this.form.controls.code.setErrors({ duplicate: true });
    }

    if (duplicateWarehouse || duplicateCodeWarehouse) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitted.emit({
      name: rawValue.name.trim(),
      code: rawValue.code.trim(),
      address: this.nullIfEmpty(rawValue.address),
      description: this.nullIfEmpty(rawValue.description),
      isActive: rawValue.isActive
    });
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }
}
