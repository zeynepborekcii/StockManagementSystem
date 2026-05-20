import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { Notification } from '../models/notification.model';

@Injectable({
  providedIn: 'root'
})
export class NotificationsApiService {
  private readonly httpClient = inject(HttpClient);

  getNotifications(): Observable<Notification[]> {
    return this.httpClient.get<Notification[]>(`${API_BASE_URL}/notifications`);
  }

  markAsRead(notificationId: string): Observable<void> {
    return this.httpClient.patch<void>(`${API_BASE_URL}/notifications/${notificationId}/read`, {});
  }
}
