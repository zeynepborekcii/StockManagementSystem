import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Product } from '../../products/models/product.model';
import { WarehouseStock } from '../../products/models/warehouse-stock.model';
import { PurchaseRequestCreate } from '../models/purchase-request-create.model';
import { ReplenishmentRequest } from '../models/replenishment-request.model';
import { TransferRequestCreate } from '../models/transfer-request-create.model';
import { Warehouse } from '../models/warehouse.model';

@Injectable({
  providedIn: 'root'
})
export class ReplenishmentApiService {
  private readonly httpClient = inject(HttpClient);

  getProducts(): Observable<Product[]> {
    return this.httpClient.get<Product[]>(`${API_BASE_URL}/products`);
  }

  getWarehouses(): Observable<Warehouse[]> {
    return this.httpClient.get<Warehouse[]>(`${API_BASE_URL}/warehouses`);
  }

  getWarehouseStocks(): Observable<WarehouseStock[]> {
    return this.httpClient.get<WarehouseStock[]>(`${API_BASE_URL}/warehouse-stocks`);
  }

  getReplenishmentRequests(): Observable<ReplenishmentRequest[]> {
    return this.httpClient.get<ReplenishmentRequest[]>(`${API_BASE_URL}/replenishment-requests`);
  }

  createPurchaseRequest(request: PurchaseRequestCreate): Observable<unknown> {
    return this.httpClient.post(`${API_BASE_URL}/replenishment-requests/purchase`, request);
  }

  executeDirectTransfer(request: TransferRequestCreate): Observable<void> {
    return this.httpClient.post<void>(`${API_BASE_URL}/replenishment-requests/transfer`, request);
  }

  approveRequest(requestId: string): Observable<ReplenishmentRequest> {
    return this.httpClient.patch<ReplenishmentRequest>(`${API_BASE_URL}/replenishment-requests/${requestId}/approve`, {});
  }

  rejectRequest(requestId: string): Observable<ReplenishmentRequest> {
    return this.httpClient.patch<ReplenishmentRequest>(`${API_BASE_URL}/replenishment-requests/${requestId}/reject`, {});
  }
}
