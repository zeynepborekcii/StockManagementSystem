import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { Table, TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { InvoiceDetailDialogComponent } from '../../components/invoice-detail-dialog/invoice-detail-dialog.component';
import { Invoice } from '../../models/invoice.model';
import { InvoicePdfDownloadService } from '../../services/invoice-pdf-download.service';
import { InvoicesApiService } from '../../services/invoices-api.service';

@Component({
  selector: 'app-purchase-invoices-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    ToastModule,
    TooltipModule,
    BackButtonComponent,
    TranslatePipe,
    LocalizedDatePipe,
    DecimalPipe,
    InvoiceDetailDialogComponent
  ],
  providers: [MessageService],
  templateUrl: './purchase-invoices-page.component.html',
  styleUrl: './purchase-invoices-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class PurchaseInvoicesPageComponent implements OnInit {
  private readonly invoicesApiService = inject(InvoicesApiService);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly translationService = inject(TranslationService);
  private readonly invoicePdfDownloadService = inject(InvoicePdfDownloadService);

  readonly invoices = signal<Invoice[]>([]);
  readonly selectedInvoice = signal<Invoice | null>(null);
  readonly downloadingInvoiceIds = signal<ReadonlySet<string>>(new Set<string>());
  readonly isLoading = signal(true);
  readonly searchTerm = signal('');
  readonly totalGrandAmount = computed(() => this.invoices().reduce((total, invoice) => total + invoice.grandTotal, 0));
  readonly totalVatAmount = computed(() => this.invoices().reduce((total, invoice) => total + invoice.vatTotal, 0));
  readonly lineCount = computed(() => this.invoices().reduce((total, invoice) => total + invoice.lines.length, 0));
  readonly filteredCount = computed(() => this.invoices().length);
  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('invoices.table.pageReport', {
      first: '{first}',
      last: '{last}',
      totalRecords: '{totalRecords}'
    })
  );

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading.set(true);
    this.invoicesApiService
      .getPurchaseInvoices()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (invoices) => this.invoices.set(invoices),
        error: (error) => this.showError(this.translationService.translate('invoices.messages.loadPurchaseError'), error)
      });
  }

  applyGlobalFilter(table: Table, event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchTerm.set(value);
    table.filterGlobal(value, 'contains');
  }

  clearFilters(table: Table): void {
    this.searchTerm.set('');
    table.clear();
  }

  openDetail(invoice: Invoice): void {
    this.selectedInvoice.set(invoice);
    this.invoicesApiService.getInvoice(invoice.id).subscribe({
      next: (invoiceDetail) => {
        if (this.selectedInvoice()?.id === invoice.id) {
          this.selectedInvoice.set(invoiceDetail);
        }
      },
      error: (error) => this.showError(this.translationService.translate('invoices.messages.loadDetailError'), error)
    });
  }

  closeDetail(): void {
    this.selectedInvoice.set(null);
  }

  downloadPdf(invoice: Invoice): void {
    if (this.isPdfDownloading(invoice.id)) {
      return;
    }

    this.setPdfDownloading(invoice.id, true);

    this.invoicePdfDownloadService
      .download(invoice)
      .pipe(finalize(() => this.setPdfDownloading(invoice.id, false)))
      .subscribe({
        next: () => undefined,
        error: (error) => this.showError(this.translationService.translate('invoices.messages.downloadPdfError'), error)
      });
  }

  isPdfDownloading(invoiceId: string): boolean {
    return this.downloadingInvoiceIds().has(invoiceId);
  }

  getProductSummary(invoice: Invoice): string {
    const firstLine = invoice.lines[0];

    if (!firstLine) {
      return this.translationService.translate('common.values.notSet');
    }

    const firstProductName = firstLine.productName || this.translationService.translate('common.values.notSet');
    const remainingLineCount = invoice.lines.length - 1;

    return remainingLineCount > 0
      ? this.translationService.translate('invoices.table.productSummaryMore', {
          product: firstProductName,
          count: remainingLineCount
        })
      : firstProductName;
  }

  getProductSummaryDetail(invoice: Invoice): string {
    return invoice.lines
      .map((line) => line.productName || line.productSku)
      .filter(Boolean)
      .join(', ');
  }

  private showError(summary: string, error: unknown): void {
    this.messageService.add({ severity: 'error', summary, detail: this.apiErrorService.getMessage(error) });
  }

  private setPdfDownloading(invoiceId: string, isDownloading: boolean): void {
    this.downloadingInvoiceIds.update((currentIds) => {
      const nextIds = new Set(currentIds);

      if (isDownloading) {
        nextIds.add(invoiceId);
      } else {
        nextIds.delete(invoiceId);
      }

      return nextIds;
    });
  }
}
