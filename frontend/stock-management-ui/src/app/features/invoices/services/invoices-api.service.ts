import { HttpClient, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { TranslationService } from '../../../core/services/translation.service';
import { Invoice } from '../models/invoice.model';

@Injectable({
  providedIn: 'root'
})
export class InvoicesApiService {
  private readonly httpClient = inject(HttpClient);
  private readonly translationService = inject(TranslationService);

  getSalesInvoices(): Observable<Invoice[]> {
    return this.httpClient.get<Invoice[]>(`${API_BASE_URL}/invoices/sales`);
  }

  getPurchaseInvoices(): Observable<Invoice[]> {
    return this.httpClient.get<Invoice[]>(`${API_BASE_URL}/invoices/purchase`);
  }

  getInvoice(invoiceId: string): Observable<Invoice> {
    return this.httpClient.get<Invoice>(`${API_BASE_URL}/invoices/${invoiceId}`);
  }

  getInvoicePdf(invoiceId: string): Observable<HttpResponse<Blob>> {
    const language = this.translationService.currentLanguage();

    return this.httpClient.get(`${API_BASE_URL}/invoices/${invoiceId}/pdf`, {
      headers: {
        'Accept-Language': language
      },
      observe: 'response',
      params: {
        lang: language
      },
      responseType: 'blob'
    });
  }
}
