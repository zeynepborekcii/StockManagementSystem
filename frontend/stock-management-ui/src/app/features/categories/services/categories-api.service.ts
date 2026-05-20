import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Category } from '../models/category.model';
import { CategoryUpsert } from '../models/category-upsert.model';

@Injectable({
  providedIn: 'root'
})
export class CategoriesApiService {
  private readonly httpClient = inject(HttpClient);

  getCategories(): Observable<Category[]> {
    return this.httpClient.get<Category[]>(`${API_BASE_URL}/categories`);
  }

  createCategory(request: CategoryUpsert): Observable<Category> {
    return this.httpClient.post<Category>(`${API_BASE_URL}/categories`, request);
  }

  updateCategory(categoryId: string, request: CategoryUpsert): Observable<Category> {
    return this.httpClient.put<Category>(`${API_BASE_URL}/categories/${categoryId}`, request);
  }

  deleteCategory(categoryId: string): Observable<void> {
    return this.httpClient.delete<void>(`${API_BASE_URL}/categories/${categoryId}`);
  }
}
