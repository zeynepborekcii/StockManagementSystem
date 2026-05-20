import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { TranslationService } from '../../../../core/services/translation.service';
import { NotificationView } from '../../models/notification.model';
import { NotificationPresentationService } from '../../services/notification-presentation.service';
import { NotificationsStoreService } from '../../services/notifications-store.service';

type NotificationsViewMode = 'table' | 'grid';

@Component({
  selector: 'app-notifications-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    InputTextModule,
    IconFieldModule,
    InputIconModule,
    TagModule,
    BackButtonComponent,
    TranslatePipe,
    LocalizedDatePipe
  ],
  templateUrl: './notifications-page.component.html',
  styleUrl: './notifications-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class NotificationsPageComponent {
  private readonly notificationsStore = inject(NotificationsStoreService);
  private readonly router = inject(Router);
  private readonly translationService = inject(TranslationService);
  private readonly notificationPresentationService = inject(NotificationPresentationService);

  readonly notifications = this.notificationsStore.notifications;
  readonly isLoading = this.notificationsStore.isLoading;
  readonly unreadCount = this.notificationsStore.unreadCount;
  readonly searchTerm = signal('');
  readonly viewMode = signal<NotificationsViewMode>('table');
  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('notifications.table.pageReport', {
      first: '{first}',
      last: '{last}',
      totalRecords: '{totalRecords}'
    })
  );

  readonly readCount = computed(() => this.notifications().filter((notification) => notification.isRead).length);
  readonly filteredNotifications = computed(() => {
    const locale = this.translationService.currentLocale();
    const searchTerm = this.searchTerm().trim().toLocaleLowerCase(locale);

    if (!searchTerm) {
      return this.notifications();
    }

    return this.notifications().filter((notification) => {
      const haystack = [
        notification.displayTitle,
        notification.displayMessage,
        this.getTypeLabel(notification),
        notification.redirectUrl
      ]
        .filter(Boolean)
        .join(' ')
        .toLocaleLowerCase(locale);

      return haystack.includes(searchTerm);
    });
  });

  refresh(): void {
    this.notificationsStore.refresh();
  }

  updateSearch(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchTerm.set(value);
  }

  clearFilters(): void {
    this.searchTerm.set('');
  }

  markAsRead(notification: NotificationView, event?: Event): void {
    event?.stopPropagation();

    if (notification.isRead) {
      return;
    }

    this.notificationsStore.markAsRead(notification.id);
  }

  openNotification(notification: NotificationView, event?: Event): void {
    event?.stopPropagation();

    if (!notification.isRead) {
      this.notificationsStore.markAsRead(notification.id);
    }

    void this.router.navigate(['/notifications', notification.id]);
  }

  getTypeLabel(notification: NotificationView): string {
    return this.notificationPresentationService.getTypeLabel(notification);
  }

  getTypeSeverity(notification: NotificationView): 'info' | 'warn' | 'danger' | 'success' | 'secondary' | 'contrast' {
    return this.notificationPresentationService.getTypeSeverity(notification);
  }

  hasRedirect(notification: NotificationView): boolean {
    return Boolean(notification.redirectUrl);
  }

  trackByNotificationId(_: number, notification: NotificationView): string {
    return notification.id;
  }
}
