import { HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable, tap } from 'rxjs';
import { Invoice } from '../models/invoice.model';
import { InvoicesApiService } from './invoices-api.service';

export class EmptyInvoicePdfError extends Error {
  constructor() {
    super('Invoice PDF response was empty.');
    this.name = 'EmptyInvoicePdfError';
  }
}

@Injectable({
  providedIn: 'root'
})
export class InvoicePdfDownloadService {
  private readonly invoicesApiService = inject(InvoicesApiService);

  download(invoice: Invoice): Observable<void> {
    return this.invoicesApiService.getInvoicePdf(invoice.id).pipe(
      map((response) => this.toDownload(response, invoice.invoiceNumber)),
      tap((download) => this.save(download.blob, download.fileName)),
      map(() => undefined)
    );
  }

  private toDownload(response: HttpResponse<Blob>, invoiceNumber: string): { blob: Blob; fileName: string } {
    const pdf = response.body;
    if (!pdf || pdf.size === 0) {
      throw new EmptyInvoicePdfError();
    }

    return {
      blob: pdf,
      fileName: this.getFileName(response) ?? `${this.sanitizeFileName(invoiceNumber)}.pdf`
    };
  }

  private save(pdf: Blob, fileName: string): void {
    const url = URL.createObjectURL(pdf);
    const link = document.createElement('a');

    link.href = url;
    link.download = fileName;
    link.style.display = 'none';
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  private sanitizeFileName(value: string): string {
    return value.replace(/[<>:"/\\|?*]+/g, '-');
  }

  private getFileName(response: HttpResponse<Blob>): string | null {
    const disposition = response.headers.get('content-disposition');
    if (!disposition) {
      return null;
    }

    const utf8FileName = /(?:^|;)\s*filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1];
    if (utf8FileName) {
      return this.decodeFileName(utf8FileName);
    }

    return /(?:^|;)\s*filename=(?:"([^"]+)"|([^;]+))/i.exec(disposition)?.slice(1).find(Boolean)?.trim() ?? null;
  }

  private decodeFileName(value: string): string | null {
    try {
      return decodeURIComponent(value.trim().replace(/^"|"$/g, ''));
    } catch {
      return null;
    }
  }
}
