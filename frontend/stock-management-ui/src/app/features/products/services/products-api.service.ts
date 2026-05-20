import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Category } from '../models/category.model';
import { Product } from '../models/product.model';
import { ProductUpsert } from '../models/product-upsert.model';
import { WarehouseStock } from '../models/warehouse-stock.model';

@Injectable({
  providedIn: 'root'
})
export class ProductsApiService {
  private readonly httpClient = inject(HttpClient);

  getProducts(): Observable<Product[]> {
    return this.httpClient.get<Product[]>(`${API_BASE_URL}/products`);
  }

  getCategories(): Observable<Category[]> {
    return this.httpClient.get<Category[]>(`${API_BASE_URL}/categories`);
  }

  getWarehouseStocks(): Observable<WarehouseStock[]> {
    return this.httpClient.get<WarehouseStock[]>(`${API_BASE_URL}/warehouse-stocks`);
  }

  createProduct(request: ProductUpsert): Observable<Product> {
    return this.httpClient.post<Product>(`${API_BASE_URL}/products`, request);
  }

  updateProduct(productId: string, request: ProductUpsert): Observable<Product> {
    return this.httpClient.put<Product>(`${API_BASE_URL}/products/${productId}`, request);
  }

  uploadProductImage(productId: string, file: File): Observable<Product> {
    const formData = new FormData();
    formData.append('file', file);

    return this.httpClient.post<Product>(`${API_BASE_URL}/products/${productId}/image`, formData);
  }

  deleteProduct(productId: string): Observable<void> {
    return this.httpClient.delete<void>(`${API_BASE_URL}/products/${productId}`);
  }
}
