import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { MultiSelectModule } from 'primeng/multiselect';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { Warehouse } from '../../../warehouses/models/warehouse.model';
import { UserListItem } from '../../models/user-list-item.model';

@Component({
  selector: 'app-user-warehouse-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, DialogModule, ButtonModule, MultiSelectModule, BackButtonComponent, TranslatePipe],
  templateUrl: './user-warehouse-dialog.component.html',
  styleUrl: './user-warehouse-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class UserWarehouseDialogComponent {
  private readonly formBuilder = inject(FormBuilder);
  private closeRequested = false;

  readonly visible = input.required<boolean>();
  readonly saving = input<boolean>(false);
  readonly user = input<UserListItem | null>(null);
  readonly availableWarehouses = input.required<Warehouse[]>();

  readonly closed = output<void>();
  readonly submitted = output<string[]>();

  readonly form = this.formBuilder.nonNullable.group({
    assignedWarehouseIds: [[] as string[]]
  });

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
      if (!this.visible()) {
        return;
      }

      this.closeRequested = false;
      this.form.patchValue({
        assignedWarehouseIds: this.user()?.assignedWarehouseIds ?? []
      });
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

  save(): void {
    this.submitted.emit(this.form.getRawValue().assignedWarehouseIds);
  }
}
