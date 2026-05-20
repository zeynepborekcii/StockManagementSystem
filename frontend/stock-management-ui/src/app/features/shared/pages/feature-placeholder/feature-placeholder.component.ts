import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';

@Component({
  selector: 'app-feature-placeholder',
  standalone: true,
  imports: [BackButtonComponent, TranslatePipe],
  templateUrl: './feature-placeholder.component.html',
  styleUrl: './feature-placeholder.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FeaturePlaceholderComponent {
  readonly title = input.required<string>();
  readonly subtitle = input.required<string>();
  readonly badge = input<string>('Module');
}
