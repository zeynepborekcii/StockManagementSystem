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
import { Supplier } from '../../models/supplier.model';
import { SupplierUpsert } from '../../models/supplier-upsert.model';

@Component({
  selector: 'app-supplier-form-dialog',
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
  templateUrl: './supplier-form-dialog.component.html',
  styleUrl: './supplier-form-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SupplierFormDialogComponent {
  private readonly formBuilder = inject(FormBuilder);
  private closeRequested = false;

  readonly visible = input.required<boolean>();
  readonly supplier = input<Supplier | null>(null);
  readonly saving = input<boolean>(false);

  readonly closed = output<void>();
  readonly submitted = output<SupplierUpsert>();

  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    contactPerson: ['', [Validators.maxLength(150)]],
    phone: ['', [Validators.maxLength(50)]],
    email: ['', [Validators.email, Validators.maxLength(256)]],
    taxNumber: ['', [Validators.maxLength(50)]],
    address: ['', [Validators.maxLength(500)]],
    notes: ['', [Validators.maxLength(1000)]],
    isActive: [true, [Validators.required]]
  });

  constructor() {
    effect(() => {
      if (!this.visible()) {
        return;
      }

      this.closeRequested = false;
      const supplier = this.supplier();

      this.form.reset({
        name: supplier?.name ?? '',
        contactPerson: supplier?.contactPerson ?? '',
        phone: supplier?.phone ?? '',
        email: supplier?.email ?? '',
        taxNumber: supplier?.taxNumber ?? '',
        address: supplier?.address ?? '',
        notes: supplier?.notes ?? '',
        isActive: supplier?.isActive ?? true
      });
    });
  }

  get title(): string {
    return this.supplier() ? 'suppliers.form.editTitle' : 'suppliers.form.createTitle';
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
      contactPerson: this.nullIfEmpty(rawValue.contactPerson),
      phone: this.nullIfEmpty(rawValue.phone),
      email: this.nullIfEmpty(rawValue.email),
      taxNumber: this.nullIfEmpty(rawValue.taxNumber),
      address: this.nullIfEmpty(rawValue.address),
      notes: this.nullIfEmpty(rawValue.notes),
      isActive: rawValue.isActive
    });
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }
}
