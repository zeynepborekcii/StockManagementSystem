import { ChangeDetectionStrategy, Component, HostListener, computed, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { SidebarComponent } from '../sidebar/sidebar.component';
import { TopbarComponent } from '../topbar/topbar.component';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, SidebarComponent, TopbarComponent],
  templateUrl: './app-shell.component.html',
  styleUrl: './app-shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AppShellComponent {
  readonly isMobileLayout = signal(this.resolveIsMobileLayout());
  readonly mobileSidebarOpen = signal(false);
  readonly showSidebar = computed(() => !this.isMobileLayout() || this.mobileSidebarOpen());

  openSidebar(): void {
    if (!this.isMobileLayout()) {
      return;
    }

    this.mobileSidebarOpen.set(true);
  }

  closeSidebar(): void {
    this.mobileSidebarOpen.set(false);
  }

  @HostListener('window:resize')
  handleResize(): void {
    const isMobile = this.resolveIsMobileLayout();
    this.isMobileLayout.set(isMobile);

    if (!isMobile) {
      this.mobileSidebarOpen.set(false);
    }
  }

  private resolveIsMobileLayout(): boolean {
    return typeof window !== 'undefined' ? window.innerWidth <= 1100 : false;
  }
}
