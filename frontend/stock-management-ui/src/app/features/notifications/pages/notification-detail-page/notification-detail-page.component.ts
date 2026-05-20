import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { NotificationView } from '../../models/notification.model';
import { NotificationPresentationService } from '../../services/notification-presentation.service';
import { NotificationsStoreService } from '../../services/notifications-store.service';

@Component({
  selector: 'app-notification-detail-page',
  standalone: true,
  imports: [CommonModule, ButtonModule, TagModule, BackButtonComponent, TranslatePipe, LocalizedDatePipe],
  templateUrl: './notification-detail-page.component.html',
  styleUrl: './notification-detail-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class NotificationDetailPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly notificationsStore = inject(NotificationsStoreService);
  private readonly notificationPresentationService = inject(NotificationPresentationService);

  private hasRequestedRefresh = false;

  readonly notificationId = this.route.snapshot.paramMap.get('id') ?? '';
  readonly isLoading = this.notificationsStore.isLoading;
  readonly notification = computed(() => this.notificationsStore.getNotificationById(this.notificationId));

  constructor() {
    effect(() => {
      const notification = this.notification();

      if (notification && !notification.isRead) {
        this.notificationsStore.markAsRead(notification.id);
      }

      if (!notification && !this.isLoading() && !this.hasRequestedRefresh) {
        this.hasRequestedRefresh = true;
        this.notificationsStore.refresh();
      }
    });
  }

  getTypeLabel(notification: NotificationView): string {
    return this.notificationPresentationService.getTypeLabel(notification);
  }

  getTypeSeverity(notification: NotificationView): 'info' | 'warn' | 'danger' | 'success' | 'secondary' | 'contrast' {
    return this.notificationPresentationService.getTypeSeverity(notification);
  }
}
