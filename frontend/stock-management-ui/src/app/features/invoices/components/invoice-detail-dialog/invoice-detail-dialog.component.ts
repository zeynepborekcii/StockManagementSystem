import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TableModule } from 'primeng/table';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { Invoice } from '../../models/invoice.model';

export type InvoiceDetailKind = 'sales' | 'purchase';

@Component({
  selector: 'app-invoice-detail-dialog',
  standalone: true,
  imports: [
    CommonModule,
    DialogModule,
    ButtonModule,
    TableModule,
    BackButtonComponent,
    TranslatePipe,
    LocalizedDatePipe,
    DecimalPipe
  ],
  templateUrl: './invoice-detail-dialog.component.html',
  styleUrl: './invoice-detail-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class InvoiceDetailDialogComponent {
  readonly visible = input.required<boolean>();
  readonly invoice = input<Invoice | null>(null);
  readonly kind = input.required<InvoiceDetailKind>();
  readonly isPdfDownloading = input<boolean>(false);
  readonly closed = output<void>();
  readonly downloadPdf = output<Invoice>();

  readonly partyName = computed(() => {
    const invoice = this.invoice();
    return this.kind() === 'sales' ? invoice?.customerName : invoice?.supplierName;
  });

  get partyLabelKey(): string {
    return this.kind() === 'sales' ? 'invoices.fields.customer' : 'invoices.fields.supplier';
  }

  get typeLabelKey(): string {
    return this.kind() === 'sales' ? 'invoices.detail.salesType' : 'invoices.detail.purchaseType';
  }

  requestPdfDownload(invoice: Invoice): void {
    this.downloadPdf.emit(invoice);
  }

  handleVisibleChange(nextVisible: boolean): void {
    if (!nextVisible) {
      this.closed.emit();
    }
  }
}
