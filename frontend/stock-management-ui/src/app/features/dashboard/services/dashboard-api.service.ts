import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/constants/api.constants';
import { DashboardSummary } from '../models/dashboard-summary.model';

@Injectable({
  providedIn: 'root'
})
export class DashboardApiService {
  private readonly httpClient = inject(HttpClient);

  getSummary(): Observable<DashboardSummary> {
    return this.httpClient.get<DashboardSummary>(`${API_BASE_URL}/dashboard/summary`);
  }
}
