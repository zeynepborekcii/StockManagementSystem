import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Warehouse } from '../models/warehouse.model';
import { WarehouseUpsert } from '../models/warehouse-upsert.model';

@Injectable({
  providedIn: 'root'
})
export class WarehousesApiService {
  private readonly httpClient = inject(HttpClient);

  getWarehouses(): Observable<Warehouse[]> {
    return this.httpClient.get<Warehouse[]>(`${API_BASE_URL}/warehouses`);
  }

  createWarehouse(request: WarehouseUpsert): Observable<Warehouse> {
    return this.httpClient.post<Warehouse>(`${API_BASE_URL}/warehouses`, request);
  }

  updateWarehouse(warehouseId: string, request: WarehouseUpsert): Observable<Warehouse> {
    return this.httpClient.put<Warehouse>(`${API_BASE_URL}/warehouses/${warehouseId}`, request);
  }

  deleteWarehouse(warehouseId: string): Observable<void> {
    return this.httpClient.delete<void>(`${API_BASE_URL}/warehouses/${warehouseId}`);
  }
}
