import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/services/auth.service';
import { Notification, NotificationView } from '../models/notification.model';
import { NotificationsApiService } from './notifications-api.service';
import { NotificationPresentationService } from './notification-presentation.service';

@Injectable({
  providedIn: 'root'
})
export class NotificationsStoreService {
  private readonly authService = inject(AuthService);
  private readonly notificationsApiService = inject(NotificationsApiService);
  private readonly notificationPresentationService = inject(NotificationPresentationService);
  private readonly loadedUserId = signal<string | null>(null);
  private readonly notificationsState = signal<Notification[]>([]);
  private readonly loadingState = signal(false);

  readonly notifications = computed<NotificationView[]>(() =>
    [...this.notificationsState()]
      .map((notification) => this.notificationPresentationService.present(notification))
      .sort((first, second) => Date.parse(second.createdOnUtc) - Date.parse(first.createdOnUtc))
  );
  readonly recentNotifications = computed(() => this.notifications().slice(0, 10));
  readonly unreadCount = computed(() => this.notifications().filter((notification) => !notification.isRead).length);
  readonly isLoading = computed(() => this.loadingState());

  constructor() {
    effect(() => {
      const currentUser = this.authService.currentUser();

      if (!currentUser) {
        this.loadedUserId.set(null);
        this.notificationsState.set([]);
        return;
      }

      if (this.loadedUserId() === currentUser.id) {
        return;
      }

      this.refresh();
    });
  }

  refresh(): void {
    const currentUser = this.authService.currentUser();

    if (!currentUser) {
      this.notificationsState.set([]);
      this.loadedUserId.set(null);
      return;
    }

    this.loadingState.set(true);

    this.notificationsApiService
      .getNotifications()
      .pipe(finalize(() => this.loadingState.set(false)))
      .subscribe({
        next: (notifications) => {
          this.notificationsState.set(notifications);
          this.loadedUserId.set(currentUser.id);
        },
        error: () => {
          this.loadedUserId.set(currentUser.id);
        }
      });
  }

  markAsRead(notificationId: string): void {
    const notification = this.notificationsState().find((item) => item.id === notificationId);

    if (notification?.isRead) {
      return;
    }

    if (notification) {
      this.notificationsState.update((notifications) =>
        notifications.map((item) => (item.id === notificationId ? { ...item, isRead: true } : item))
      );
    }

    this.notificationsApiService.markAsRead(notificationId).subscribe({
      error: () => {
        if (notification) {
          this.notificationsState.update((notifications) =>
            notifications.map((item) => (item.id === notificationId ? { ...item, isRead: false } : item))
          );
        }
      }
    });
  }

  getNotificationById(notificationId: string): NotificationView | null {
    const notification = this.notificationsState().find((item) => item.id === notificationId);
    return notification ? this.notificationPresentationService.present(notification) : null;
  }
}
