import { Notification } from '../../notifications/models/notification.model';
import { DashboardStockMovement } from './dashboard-stock-movement.model';

export interface DashboardSummary {
  totalProducts: number;
  totalWarehouses: number;
  criticalStockCount: number;
  recentStockMovements: DashboardStockMovement[];
  recentNotifications: Notification[];
}
