import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Category } from '../../products/models/category.model';
import { Product } from '../../products/models/product.model';
import { WarehouseStock } from '../../products/models/warehouse-stock.model';

@Injectable({
  providedIn: 'root'
})
export class CriticalStocksApiService {
  private readonly httpClient = inject(HttpClient);

  getCriticalWarehouseStocks(): Observable<WarehouseStock[]> {
    return this.httpClient.get<WarehouseStock[]>(`${API_BASE_URL}/warehouse-stocks/critical`);
  }

  getAllWarehouseStocks(): Observable<WarehouseStock[]> {
    return this.httpClient.get<WarehouseStock[]>(`${API_BASE_URL}/warehouse-stocks`);
  }

  getProducts(): Observable<Product[]> {
    return this.httpClient.get<Product[]>(`${API_BASE_URL}/products`);
  }

  getCategories(): Observable<Category[]> {
    return this.httpClient.get<Category[]>(`${API_BASE_URL}/categories`);
  }
}
