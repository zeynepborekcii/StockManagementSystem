import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, output, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { Menu, MenuModule } from 'primeng/menu';
import { Popover, PopoverModule } from 'primeng/popover';
import { ROLE_NAMES } from '../../../core/constants/roles';
import { LocalizedDatePipe } from '../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../core/pipes/translate.pipe';
import { AuthService } from '../../../core/services/auth.service';
import { AppLanguage, TranslationService } from '../../../core/services/translation.service';
import { NotificationsStoreService } from '../../../features/notifications/services/notifications-store.service';

@Component({
  selector: 'app-topbar',
  standalone: true,
  imports: [CommonModule, RouterLink, ButtonModule, MenuModule, PopoverModule, TranslatePipe, LocalizedDatePipe],
  templateUrl: './topbar.component.html',
  styleUrl: './topbar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TopbarComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly translationService = inject(TranslationService);
  private readonly notificationsStore = inject(NotificationsStoreService);

  readonly currentUser = this.authService.currentUser;
  readonly displayName = this.authService.displayName;
  readonly avatarInitials = this.authService.avatarInitials;
  readonly currentRole = computed(() => this.currentUser()?.roles[0] ?? ROLE_NAMES.user);
  readonly currentLanguage = this.translationService.currentLanguage;
  readonly availableLanguages = this.translationService.availableLanguages;
  readonly notifications = this.notificationsStore.recentNotifications;
  readonly unreadNotificationsCount = this.notificationsStore.unreadCount;
  readonly notificationsPanelOpen = signal(false);
  readonly userMenuOpen = signal(false);
  readonly userMenuItems = computed<MenuItem[]>(() => {
    this.currentLanguage();

    return [
      {
        label: this.translationService.translate('sidebar.menu.profile'),
        icon: 'pi pi-user',
        command: () => this.openProfile()
      },
      {
        label: this.translationService.translate('common.buttons.logout'),
        icon: 'pi pi-sign-out',
        styleClass: 'topbar__overlay-menu-item--danger',
        command: () => this.logout()
      }
    ];
  });

  readonly sidebarToggle = output<void>();

  switchLanguage(language: AppLanguage): void {
    void this.translationService.setLanguage(language);
  }

  toggleSidebar(): void {
    this.sidebarToggle.emit();
  }

  toggleNotificationsPanel(event: Event, popover: Popover): void {
    popover.toggle(event);
  }

  handleNotificationsPanelShow(): void {
    this.notificationsPanelOpen.set(true);
  }

  handleNotificationsPanelHide(): void {
    this.notificationsPanelOpen.set(false);
  }

  openAllNotifications(popover: Popover): void {
    popover.hide();
    void this.router.navigate(['/notifications']);
  }

  openNotification(notificationId: string, isRead: boolean, popover: Popover): void {
    if (!isRead) {
      this.notificationsStore.markAsRead(notificationId);
    }

    popover.hide();
    void this.router.navigate(['/notifications', notificationId]);
  }

  toggleUserMenu(event: Event, menu: Menu): void {
    menu.toggle(event);
  }

  handleUserMenuShow(): void {
    this.userMenuOpen.set(true);
  }

  handleUserMenuHide(): void {
    this.userMenuOpen.set(false);
  }

  openProfile(): void {
    void this.router.navigate(['/profile']);
  }

  logout(): void {
    this.authService.logout();
    void this.router.navigate(['/auth/login']);
  }
}
