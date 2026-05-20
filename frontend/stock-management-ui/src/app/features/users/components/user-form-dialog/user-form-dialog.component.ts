import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { MultiSelectModule } from 'primeng/multiselect';
import { PasswordModule } from 'primeng/password';
import { SelectModule } from 'primeng/select';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { AppRole } from '../../../../core/constants/roles';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { TranslationService } from '../../../../core/services/translation.service';
import { Warehouse } from '../../../warehouses/models/warehouse.model';
import { CreateUserRequest } from '../../models/create-user-request.model';

@Component({
  selector: 'app-user-form-dialog',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    DialogModule,
    ButtonModule,
    InputTextModule,
    MultiSelectModule,
    PasswordModule,
    SelectModule,
    BackButtonComponent,
    TranslatePipe
  ],
  templateUrl: './user-form-dialog.component.html',
  styleUrl: './user-form-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class UserFormDialogComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly translationService = inject(TranslationService);
  private closeRequested = false;

  readonly visible = input.required<boolean>();
  readonly saving = input<boolean>(false);
  readonly availableRoles = input.required<AppRole[]>();
  readonly availableWarehouses = input.required<Warehouse[]>();

  readonly closed = output<void>();
  readonly submitted = output<CreateUserRequest>();

  readonly form = this.formBuilder.nonNullable.group({
    firstName: ['', [Validators.maxLength(100)]],
    lastName: ['', [Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required]],
    role: [null as AppRole | null, [Validators.required]],
    assignedWarehouseIds: [[] as string[]]
  });

  readonly roleOptions = computed(() =>
    this.availableRoles().map((role) => ({
      label: this.translationService.translate(`roles.${role}`),
      value: role
    }))
  );
  readonly warehouseOptions = computed(() =>
    this.availableWarehouses()
      .filter((warehouse) => warehouse.isActive)
      .map((warehouse) => ({
        label: `${warehouse.name} (${warehouse.code})`,
        value: warehouse.id
      }))
  );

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
      this.form.reset({
        firstName: '',
        lastName: '',
        email: '',
        password: '',
        role: null,
        assignedWarehouseIds: []
      });
    this.closed.emit();
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const rawValue = this.form.getRawValue();

    this.submitted.emit({
      firstName: this.nullIfEmpty(rawValue.firstName),
      lastName: this.nullIfEmpty(rawValue.lastName),
      email: rawValue.email.trim(),
      password: rawValue.password,
      roles: rawValue.role ? [rawValue.role] : [],
      assignedWarehouseIds: rawValue.assignedWarehouseIds
    });
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }
}
