import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { TranslatePipe } from '../../../core/pipes/translate.pipe';
import { AuthService } from '../../../core/services/auth.service';
import { ADMIN_NAVIGATION } from '../../layout.navigation';
import { NavigationItem } from '../../../core/models/navigation-item.model';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SidebarComponent {
  private readonly authService = inject(AuthService);

  readonly isMobile = input(false);
  readonly closed = output<void>();

  readonly navigationItems = computed(() =>
    ADMIN_NAVIGATION.map((item) => ({
      ...item,
      children: item.children?.filter((child) => !child.roles || this.authService.hasAnyRole(child.roles))
    })).filter((item) => this.canShowItem(item))
  );

  close(): void {
    this.closed.emit();
  }

  handleNavigation(): void {
    if (this.isMobile()) {
      this.close();
    }
  }

  private canShowItem(item: NavigationItem): boolean {
    const canAccessItem = !item.roles || this.authService.hasAnyRole(item.roles);
    const hasVisibleChildren = !!item.children?.length;

    return canAccessItem && (!!item.route || hasVisibleChildren);
  }
}
