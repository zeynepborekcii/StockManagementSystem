import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { WarehouseAccessAlertComponent } from '../../../../core/components/warehouse-access-alert/warehouse-access-alert.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { Notification } from '../../../notifications/models/notification.model';
import { NotificationPresentationService } from '../../../notifications/services/notification-presentation.service';
import { NotificationsStoreService } from '../../../notifications/services/notifications-store.service';
import { DashboardStockMovement } from '../../models/dashboard-stock-movement.model';
import { DashboardSummary } from '../../models/dashboard-summary.model';
import { DashboardApiService } from '../../services/dashboard-api.service';

@Component({
  selector: 'app-dashboard-page',
  standalone: true,
  imports: [CommonModule, TranslatePipe, LocalizedDatePipe, ButtonModule, CardModule, TableModule, TagModule, ToastModule, DecimalPipe, BackButtonComponent, WarehouseAccessAlertComponent],
  providers: [MessageService],
  templateUrl: './dashboard-page.component.html',
  styleUrl: './dashboard-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DashboardPageComponent {
  private readonly dashboardApiService = inject(DashboardApiService);
  private readonly notificationsStore = inject(NotificationsStoreService);
  private readonly notificationPresentationService = inject(NotificationPresentationService);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly authService = inject(AuthService);
  private readonly translationService = inject(TranslationService);
  private readonly router = inject(Router);

  readonly summary = signal<DashboardSummary | null>(null);
  readonly isLoading = signal(true);
  readonly isWarehouseAccessBlocked = this.authService.isWarehouseAccessBlocked;

  readonly stats = computed(() => {
    const summary = this.summary();

    return [
      { labelKey: 'dashboard.stats.products', value: summary?.totalProducts ?? 0 },
      { labelKey: 'dashboard.stats.warehouses', value: summary?.totalWarehouses ?? 0 },
      { labelKey: 'dashboard.stats.criticalStocks', value: summary?.criticalStockCount ?? 0 },
      { labelKey: 'dashboard.stats.recentNotifications', value: summary?.recentNotifications.length ?? 0 }
    ];
  });

  readonly recentStockMovements = computed(() =>
    [...(this.summary()?.recentStockMovements ?? [])]
      .sort((first, second) => Date.parse(second.timestampUtc) - Date.parse(first.timestampUtc))
      .slice(0, 10)
  );
  readonly recentNotifications = computed(() =>
    [...(this.summary()?.recentNotifications ?? [])]
      .sort((first, second) => Date.parse(second.createdOnUtc) - Date.parse(first.createdOnUtc))
      .slice(0, 10)
  );

  constructor() {
    this.loadSummary();
  }

  loadSummary(): void {
    if (this.isWarehouseAccessBlocked()) {
      this.summary.set(null);
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);

    this.dashboardApiService
      .getSummary()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (summary) => this.summary.set(summary),
        error: (error) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('dashboard.messages.loadError'),
            detail: this.normalizeError(error)
          });
        }
      });
  }

  openNotificationsPage(): void {
    void this.router.navigate(['/notifications']);
  }

  openStockMovementsPage(): void {
    void this.router.navigate(['/stock-movements']);
  }

  openNotification(notification: Notification): void {
    if (!notification.isRead) {
      this.notificationsStore.markAsRead(notification.id);
      this.summary.update((summary) =>
        summary
          ? {
              ...summary,
              recentNotifications: summary.recentNotifications.map((item) =>
                item.id === notification.id ? { ...item, isRead: true } : item
              )
            }
          : summary
      );
    }

    void this.router.navigate(['/notifications', notification.id]).catch(() => {
      this.messageService.add({
        severity: 'warn',
        summary: this.translationService.translate('notifications.messages.redirectUnavailableTitle'),
        detail: this.translationService.translate('notifications.messages.redirectUnavailableDetail')
      });
    });
  }

  getNotificationTypeLabel(notification: Notification): string {
    return this.notificationPresentationService.getTypeLabel(
      this.notificationPresentationService.present(notification)
    );
  }

  getNotificationTypeSeverity(notification: Notification): 'info' | 'warn' | 'danger' | 'success' | 'secondary' | 'contrast' {
    return this.notificationPresentationService.getTypeSeverity(
      this.notificationPresentationService.present(notification)
    );
  }

  getNotificationDisplayTitle(notification: Notification): string {
    return this.notificationPresentationService.present(notification).displayTitle;
  }

  getNotificationDisplayMessage(notification: Notification): string {
    return this.notificationPresentationService.present(notification).displayMessage;
  }

  getMovementTypeLabel(movement: DashboardStockMovement): string {
    return this.translationService.translate(`dashboard.movementTypes.${this.resolveMovementTypeKey(movement.movementType)}`);
  }

  getMovementTypeSeverity(movement: DashboardStockMovement): 'info' | 'warn' | 'danger' | 'success' | 'secondary' | 'contrast' {
    switch (this.resolveMovementTypeKey(movement.movementType)) {
      case 'inbound':
      case 'transferIn':
      case 'adjustmentIncrease':
      case 'returnFromSupplier':
        return 'success';
      case 'outbound':
      case 'transferOut':
      case 'adjustmentDecrease':
      case 'returnToSupplier':
        return 'warn';
      default:
        return 'secondary';
    }
  }

  private resolveMovementTypeKey(type: number | string): string {
    if (typeof type === 'string') {
      const normalized = type.charAt(0).toLowerCase() + type.slice(1);

      switch (normalized) {
        case 'transferIn':
        case 'transferOut':
        case 'adjustmentIncrease':
        case 'adjustmentDecrease':
        case 'returnFromSupplier':
        case 'returnToSupplier':
        case 'inbound':
        case 'outbound':
          return normalized;
      }
    }

    switch (Number(type)) {
      case 1:
        return 'inbound';
      case 2:
        return 'outbound';
      case 3:
        return 'transferIn';
      case 4:
        return 'transferOut';
      case 5:
        return 'adjustmentIncrease';
      case 6:
        return 'adjustmentDecrease';
      case 7:
        return 'returnFromSupplier';
      case 8:
        return 'returnToSupplier';
      default:
        return 'inbound';
    }
  }

  private normalizeError(error: unknown): string {
    return this.apiErrorService.getMessage(error);
  }
}
