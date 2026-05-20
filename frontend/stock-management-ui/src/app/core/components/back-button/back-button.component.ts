import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { TranslatePipe } from '../../pipes/translate.pipe';
import { NavigationHistoryService } from '../../services/navigation-history.service';

@Component({
  selector: 'app-back-button',
  standalone: true,
  imports: [ButtonModule, TranslatePipe],
  templateUrl: './back-button.component.html',
  styleUrl: './back-button.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class BackButtonComponent {
  private readonly navigationHistoryService = inject(NavigationHistoryService);

  readonly fallbackRoute = input<unknown[]>(['/dashboard']);
  readonly mode = input<'navigate' | 'close'>('navigate');
  readonly back = output<void>();

  goBack(): void {
    if (this.mode() === 'close') {
      this.back.emit();
      return;
    }

    this.navigationHistoryService.backOrFallback(this.fallbackRoute());
  }
}
