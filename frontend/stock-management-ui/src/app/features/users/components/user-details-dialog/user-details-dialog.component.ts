import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, input, output } from '@angular/core';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { UserListItem } from '../../models/user-list-item.model';

@Component({
  selector: 'app-user-details-dialog',
  standalone: true,
  imports: [CommonModule, DialogModule, TagModule, BackButtonComponent, TranslatePipe],
  templateUrl: './user-details-dialog.component.html',
  styleUrl: './user-details-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class UserDetailsDialogComponent {
  private closeRequested = false;

  readonly visible = input.required<boolean>();
  readonly user = input<UserListItem | null>(null);
  readonly closed = output<void>();

  readonly fullName = computed(() => {
    const currentUser = this.user();

    if (!currentUser) {
      return '';
    }

    const value = [currentUser.firstName, currentUser.lastName].filter(Boolean).join(' ').trim();
    return value || currentUser.email;
  });

  constructor() {
    effect(() => {
      if (this.visible()) {
        this.closeRequested = false;
      }
    });
  }

  handleVisibleChange(nextVisible: boolean): void {
    if (!nextVisible) {
      this.close();
    }
  }

  handleHide(): void {
    if (!this.closeRequested) {
      this.close();
    }
  }

  close(): void {
    if (this.closeRequested) {
      return;
    }

    this.closeRequested = true;
    this.closed.emit();
  }
}
