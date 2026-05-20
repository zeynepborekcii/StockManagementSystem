import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Customer } from '../../customers/models/customer.model';
import { Product } from '../../products/models/product.model';
import { Supplier } from '../../suppliers/models/supplier.model';
import { StockMovement } from '../models/stock-movement.model';
import { StockOperationRequest } from '../models/stock-operation-request.model';
import { Warehouse } from '../../warehouses/models/warehouse.model';

@Injectable({
  providedIn: 'root'
})
export class StockMovementsApiService {
  private readonly httpClient = inject(HttpClient);

  getStockMovements(): Observable<StockMovement[]> {
    return this.httpClient.get<StockMovement[]>(`${API_BASE_URL}/stock-movements`);
  }

  getProducts(): Observable<Product[]> {
    return this.httpClient.get<Product[]>(`${API_BASE_URL}/products`);
  }

  getWarehouses(): Observable<Warehouse[]> {
    return this.httpClient.get<Warehouse[]>(`${API_BASE_URL}/warehouses`);
  }

  getCustomers(): Observable<Customer[]> {
    return this.httpClient.get<Customer[]>(`${API_BASE_URL}/customers`);
  }

  getSuppliers(): Observable<Supplier[]> {
    return this.httpClient.get<Supplier[]>(`${API_BASE_URL}/suppliers`);
  }

  stockIn(request: StockOperationRequest): Observable<StockMovement> {
    return this.httpClient.post<StockMovement>(`${API_BASE_URL}/stock-movements/stock-in`, request);
  }

  stockOut(request: StockOperationRequest): Observable<StockMovement> {
    return this.httpClient.post<StockMovement>(`${API_BASE_URL}/stock-movements/stock-out`, request);
  }
}
