import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Customer } from '../models/customer.model';
import { CustomerUpsert } from '../models/customer-upsert.model';

@Injectable({
  providedIn: 'root'
})
export class CustomersApiService {
  private readonly httpClient = inject(HttpClient);

  getCustomers(): Observable<Customer[]> {
    return this.httpClient.get<Customer[]>(`${API_BASE_URL}/customers`);
  }

  createCustomer(request: CustomerUpsert): Observable<Customer> {
    return this.httpClient.post<Customer>(`${API_BASE_URL}/customers`, request);
  }

  updateCustomer(customerId: string, request: CustomerUpsert): Observable<Customer> {
    return this.httpClient.put<Customer>(`${API_BASE_URL}/customers/${customerId}`, request);
  }
}
