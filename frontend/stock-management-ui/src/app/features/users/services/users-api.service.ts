import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { CreateUserRequest } from '../models/create-user-request.model';
import { UserListItem } from '../models/user-list-item.model';

@Injectable({
  providedIn: 'root'
})
export class UsersApiService {
  private readonly httpClient = inject(HttpClient);

  getUsers(): Observable<UserListItem[]> {
    return this.httpClient.get<UserListItem[]>(`${API_BASE_URL}/users`);
  }

  createUser(request: CreateUserRequest): Observable<UserListItem> {
    return this.httpClient.post<UserListItem>(`${API_BASE_URL}/users`, request);
  }

  updateUserWarehouses(userId: string, warehouseIds: string[]): Observable<UserListItem> {
    return this.httpClient.put<UserListItem>(`${API_BASE_URL}/users/${userId}/warehouses`, { warehouseIds });
  }

  updateUserStatus(userId: string, isActive: boolean): Observable<UserListItem> {
    return this.httpClient.put<UserListItem>(`${API_BASE_URL}/users/${userId}/status`, { isActive });
  }

  deleteUser(userId: string): Observable<void> {
    return this.httpClient.delete<void>(`${API_BASE_URL}/users/${userId}`);
  }
}
