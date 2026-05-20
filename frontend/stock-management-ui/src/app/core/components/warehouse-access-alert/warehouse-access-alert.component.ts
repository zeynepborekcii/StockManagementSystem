import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MessageModule } from 'primeng/message';
import { TranslatePipe } from '../../pipes/translate.pipe';

@Component({
  selector: 'app-warehouse-access-alert',
  standalone: true,
  imports: [MessageModule, TranslatePipe],
  templateUrl: './warehouse-access-alert.component.html',
  styleUrl: './warehouse-access-alert.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class WarehouseAccessAlertComponent {}
