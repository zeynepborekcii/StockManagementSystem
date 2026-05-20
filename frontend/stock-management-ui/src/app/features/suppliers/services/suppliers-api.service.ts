import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Supplier } from '../models/supplier.model';
import { SupplierUpsert } from '../models/supplier-upsert.model';

@Injectable({
  providedIn: 'root'
})
export class SuppliersApiService {
  private readonly httpClient = inject(HttpClient);

  getSuppliers(): Observable<Supplier[]> {
    return this.httpClient.get<Supplier[]>(`${API_BASE_URL}/suppliers`);
  }

  createSupplier(request: SupplierUpsert): Observable<Supplier> {
    return this.httpClient.post<Supplier>(`${API_BASE_URL}/suppliers`, request);
  }

  updateSupplier(supplierId: string, request: SupplierUpsert): Observable<Supplier> {
    return this.httpClient.put<Supplier>(`${API_BASE_URL}/suppliers/${supplierId}`, request);
  }
}
