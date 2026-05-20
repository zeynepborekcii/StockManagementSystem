import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { Customer } from '../../../customers/models/customer.model';
import { Product } from '../../../products/models/product.model';
import { Supplier } from '../../../suppliers/models/supplier.model';
import { Warehouse } from '../../../warehouses/models/warehouse.model';
import { StockOperationRequest } from '../../models/stock-operation-request.model';

export type StockOperationKind = 'in' | 'out';
type StockOperationTypeValue = 0 | 1 | 2;

const STOCK_OPERATION_TYPE = {
  purchase: 1 as StockOperationTypeValue,
  sales: 2 as StockOperationTypeValue
};

@Component({
  selector: 'app-stock-operation-dialog',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    DialogModule,
    ButtonModule,
    InputNumberModule,
    SelectModule,
    TextareaModule,
    BackButtonComponent,
    TranslatePipe
  ],
  templateUrl: './stock-operation-dialog.component.html',
  styleUrl: './stock-operation-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class StockOperationDialogComponent {
  private readonly formBuilder = inject(FormBuilder);
  private closeRequested = false;

  readonly visible = input.required<boolean>();
  readonly saving = input<boolean>(false);
  readonly operation = input.required<StockOperationKind>();
  readonly products = input.required<Product[]>();
  readonly warehouses = input.required<Warehouse[]>();
  readonly customers = input.required<Customer[]>();
  readonly suppliers = input.required<Supplier[]>();

  readonly closed = output<void>();
  readonly submitted = output<StockOperationRequest>();

  readonly form = this.formBuilder.nonNullable.group({
    customerId: [''],
    supplierId: [''],
    description: ['', [Validators.maxLength(500)]],
    lines: this.formBuilder.array([this.createLineForm()])
  });

  readonly activeProducts = computed(() => this.products().filter((product) => product.isActive));
  readonly activeWarehouses = computed(() => this.warehouses().filter((warehouse) => warehouse.isActive));
  readonly activeCustomers = computed(() => this.customers().filter((customer) => customer.isActive));
  readonly activeSuppliers = computed(() => this.suppliers().filter((supplier) => supplier.isActive));
  readonly isPurchase = computed(() => this.operation() === 'in');
  readonly isSales = computed(() => this.operation() === 'out');

  constructor() {
    effect(() => {
      if (!this.visible()) {
        return;
      }

      this.closeRequested = false;

      this.form.reset({
        customerId: '',
        supplierId: '',
        description: ''
      });

      this.lines.clear();
      this.lines.push(this.createLineForm());
      this.form.patchValue({ customerId: '', supplierId: '' }, { emitEvent: false });
      this.configurePartyValidators();
    });
  }

  get titleKey(): string {
    return this.operation() === 'in' ? 'stockMovements.dialog.stockInTitle' : 'stockMovements.dialog.stockOutTitle';
  }

  get submitKey(): string {
    return this.operation() === 'in' ? 'stockMovements.actions.stockIn' : 'stockMovements.actions.stockOut';
  }

  get lines() {
    return this.form.controls.lines;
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
    if (this.form.invalid || this.lines.length === 0) {
      this.form.markAllAsTouched();
      return;
    }

    const rawValue = this.form.getRawValue();
    const operationType = this.resolveOperationType();
    const lines = rawValue.lines.map((line) => ({
      warehouseId: line.warehouseId,
      productId: line.productId,
      quantity: line.quantity
    }));
    const firstLine = lines[0];

    this.submitted.emit({
      productId: firstLine.productId,
      warehouseId: firstLine.warehouseId,
      quantity: firstLine.quantity,
      description: this.nullIfEmpty(rawValue.description),
      operationType,
      customerId: operationType === STOCK_OPERATION_TYPE.sales ? this.nullIfEmpty(rawValue.customerId) : null,
      supplierId: operationType === STOCK_OPERATION_TYPE.purchase ? this.nullIfEmpty(rawValue.supplierId) : null,
      lines
    });
  }

  addLine(): void {
    this.lines.push(this.createLineForm());
  }

  removeLine(index: number): void {
    if (this.lines.length === 1) {
      this.lines.at(0).reset({ warehouseId: '', productId: '', quantity: 1 });
      return;
    }

    this.lines.removeAt(index);
  }

  getLineUnitPrice(index: number): number {
    return this.findProduct(this.lines.at(index).controls.productId.value)?.unitPrice ?? 0;
  }

  getLineVatRate(index: number): number {
    return this.findProduct(this.lines.at(index).controls.productId.value)?.vatRate ?? 0;
  }

  getLineTotal(index: number): number {
    const line = this.lines.at(index).getRawValue();
    const product = this.findProduct(line.productId);
    const subtotal = (product?.unitPrice ?? 0) * line.quantity;
    return subtotal + (subtotal * (product?.vatRate ?? 0)) / 100;
  }

  getSubtotal(): number {
    return this.lines.controls.reduce((total, control) => {
      const product = this.findProduct(control.controls.productId.value);
      return total + (product?.unitPrice ?? 0) * control.controls.quantity.value;
    }, 0);
  }

  getVatTotal(): number {
    return this.lines.controls.reduce((total, control) => {
      const product = this.findProduct(control.controls.productId.value);
      const lineSubtotal = (product?.unitPrice ?? 0) * control.controls.quantity.value;
      return total + (lineSubtotal * (product?.vatRate ?? 0)) / 100;
    }, 0);
  }

  getGrandTotal(): number {
    return this.getSubtotal() + this.getVatTotal();
  }

  private configurePartyValidators(): void {
    const customerIdControl = this.form.controls.customerId;
    const supplierIdControl = this.form.controls.supplierId;

    customerIdControl.clearValidators();
    supplierIdControl.clearValidators();

    if (this.operation() === 'out') {
      customerIdControl.addValidators(Validators.required);
    }

    if (this.operation() === 'in') {
      supplierIdControl.addValidators(Validators.required);
    }

    customerIdControl.updateValueAndValidity({ emitEvent: false });
    supplierIdControl.updateValueAndValidity({ emitEvent: false });
  }

  private resolveOperationType(): StockOperationTypeValue {
    return this.operation() === 'in' ? STOCK_OPERATION_TYPE.purchase : STOCK_OPERATION_TYPE.sales;
  }

  private createLineForm() {
    return this.formBuilder.nonNullable.group({
      warehouseId: ['', [Validators.required]],
      productId: ['', [Validators.required]],
      quantity: [1, [Validators.required, Validators.min(0.01)]]
    });
  }

  private findProduct(productId: string): Product | undefined {
    return this.products().find((product) => product.id === productId);
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }
}
