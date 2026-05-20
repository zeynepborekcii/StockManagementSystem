import { CommonModule, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ROLE_NAMES } from '../../../../core/constants/roles';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { WarehouseAccessAlertComponent } from '../../../../core/components/warehouse-access-alert/warehouse-access-alert.component';
import { LocalizedDatePipe } from '../../../../core/pipes/localized-date.pipe';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { ReplenishmentRequest } from '../../models/replenishment-request.model';
import { ReplenishmentApiService } from '../../services/replenishment-api.service';

type ReplenishmentTypeKey = 'purchase' | 'transfer';
type ReplenishmentStatusKey = 'pending' | 'approved' | 'rejected' | 'delivered';
type ReplenishmentStatusFilter = 'all' | 'pending' | 'approved' | 'rejected';

@Component({
  selector: 'app-replenishment-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    SelectModule,
    TableModule,
    TagModule,
    ToastModule,
    BackButtonComponent,
    WarehouseAccessAlertComponent,
    TranslatePipe,
    LocalizedDatePipe,
    DecimalPipe
  ],
  providers: [MessageService],
  templateUrl: './replenishment-page.component.html',
  styleUrl: './replenishment-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ReplenishmentPageComponent implements OnInit {
  private readonly replenishmentApiService = inject(ReplenishmentApiService);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly authService = inject(AuthService);
  private readonly translationService = inject(TranslationService);
  private readonly router = inject(Router);

  readonly requests = signal<ReplenishmentRequest[]>([]);
  readonly isLoading = signal(true);
  readonly searchTerm = signal('');
  readonly statusFilter = signal<ReplenishmentStatusFilter>('all');
  readonly isDecisionBusy = signal<string | null>(null);
  readonly isSuperAdmin = computed(() => this.authService.hasAnyRole([ROLE_NAMES.superAdmin]));
  readonly canCreatePurchaseRequests = computed(() => this.authService.hasAnyRole([ROLE_NAMES.admin, ROLE_NAMES.user]));
  readonly isWarehouseAccessBlocked = this.authService.isWarehouseAccessBlocked;

  readonly filteredRequests = computed(() => {
    const locale = this.translationService.currentLocale();
    const searchTerm = this.searchTerm().trim().toLocaleLowerCase(locale);

    return this.requests()
      .filter((request) => this.statusFilter() === 'all' || this.mapStatusKey(request.status) === this.statusFilter())
      .filter((request) => {
        if (!searchTerm) {
          return true;
        }

        const haystack = [
          request.productName,
          request.productSku,
          request.targetWarehouseName,
          request.sourceWarehouseName,
          request.supplierName,
          request.requestedByEmail,
          request.note
        ]
          .filter(Boolean)
          .join(' ')
          .toLocaleLowerCase(locale);

        return haystack.includes(searchTerm);
      });
  });

  readonly purchaseCount = computed(() => this.requests().filter((request) => this.mapTypeKey(request.type) === 'purchase').length);
  readonly pendingCount = computed(() => this.requests().filter((request) => this.mapStatusKey(request.status) === 'pending').length);

  readonly statusOptions = computed(() => [
    { label: this.translationService.translate('replenishment.overview.filters.allStatuses'), value: 'all' as ReplenishmentStatusFilter },
    { label: this.translationService.translate('replenishment.overview.status.pending'), value: 'pending' as ReplenishmentStatusFilter },
    { label: this.translationService.translate('replenishment.overview.status.approved'), value: 'approved' as ReplenishmentStatusFilter },
    { label: this.translationService.translate('replenishment.overview.status.rejected'), value: 'rejected' as ReplenishmentStatusFilter }
  ]);

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    if (this.isWarehouseAccessBlocked()) {
      this.requests.set([]);
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);

    this.replenishmentApiService
      .getReplenishmentRequests()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (requests) => this.requests.set(requests),
        error: (error) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('replenishment.overview.messages.loadError'),
            detail: this.apiErrorService.getMessage(error)
          });
        }
      });
  }

  clearFilters(): void {
    this.searchTerm.set('');
    this.statusFilter.set('all');
  }

  openCreatePurchase(): void {
    if (!this.canCreatePurchaseRequests() || this.isWarehouseAccessBlocked()) {
      return;
    }

    void this.router.navigate(['/replenishment/purchase']);
  }

  openCreateTransfer(): void {
    if (!this.isSuperAdmin()) {
      return;
    }

    void this.router.navigate(['/replenishment/transfer']);
  }

  openStockIn(): void {
    if (this.isWarehouseAccessBlocked()) {
      return;
    }

    void this.router.navigate(['/stock-movements']);
  }

  canDecide(request: ReplenishmentRequest): boolean {
    return this.isSuperAdmin() && this.mapTypeKey(request.type) === 'purchase' && this.mapStatusKey(request.status) === 'pending';
  }

  canRecordStockIn(request: ReplenishmentRequest): boolean {
    return this.mapTypeKey(request.type) === 'purchase' && this.mapStatusKey(request.status) === 'approved';
  }

  approveRequest(request: ReplenishmentRequest): void {
    this.setDecisionLoading(request.id);

    this.replenishmentApiService
      .approveRequest(request.id)
      .pipe(finalize(() => this.clearDecisionLoading(request.id)))
      .subscribe({
        next: (updatedRequest) => {
          this.upsertRequest(updatedRequest);
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('replenishment.overview.messages.approveSuccessTitle'),
            detail: this.translationService.translate('replenishment.overview.messages.approveSuccessDetail')
          });
        },
        error: (error) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('replenishment.overview.messages.approveError'),
            detail: this.apiErrorService.getMessage(error)
          });
        }
      });
  }

  rejectRequest(request: ReplenishmentRequest): void {
    this.setDecisionLoading(request.id);

    this.replenishmentApiService
      .rejectRequest(request.id)
      .pipe(finalize(() => this.clearDecisionLoading(request.id)))
      .subscribe({
        next: (updatedRequest) => {
          this.upsertRequest(updatedRequest);
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('replenishment.overview.messages.rejectSuccessTitle'),
            detail: this.translationService.translate('replenishment.overview.messages.rejectSuccessDetail')
          });
        },
        error: (error) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('replenishment.overview.messages.rejectError'),
            detail: this.apiErrorService.getMessage(error)
          });
        }
      });
  }

  getTypeLabel(type: number): string {
    return this.translationService.translate(`replenishment.overview.types.${this.mapTypeKey(type)}`);
  }

  getTypeSeverity(type: number): 'contrast' | 'info' {
    return this.mapTypeKey(type) === 'purchase' ? 'contrast' : 'info';
  }

  getStatusLabel(status: number): string {
    return this.translationService.translate(`replenishment.overview.status.${this.mapStatusKey(status)}`);
  }

  getStatusHelpLabel(status: number): string {
    return this.translationService.translate(`replenishment.overview.statusHelp.${this.mapStatusKey(status)}`);
  }

  getStatusSeverity(status: number): 'secondary' | 'warn' | 'success' | 'danger' | 'contrast' | 'info' {
    switch (this.mapStatusKey(status)) {
      case 'delivered':
        return 'success';
      case 'approved':
        return 'info';
      case 'pending':
        return 'warn';
      case 'rejected':
        return 'danger';
      default:
        return 'secondary';
    }
  }

  private mapTypeKey(type: number): ReplenishmentTypeKey {
    return type === 2 ? 'purchase' : 'transfer';
  }

  private mapStatusKey(status: number): ReplenishmentStatusKey {
    switch (status) {
      case 2:
        return 'pending';
      case 3:
        return 'approved';
      case 4:
        return 'rejected';
      case 5:
        return 'delivered';
      default:
        return 'pending';
    }
  }

  private upsertRequest(updatedRequest: ReplenishmentRequest): void {
    this.requests.update((requests) =>
      requests.map((request) => (request.id === updatedRequest.id ? updatedRequest : request))
    );
  }

  private setDecisionLoading(requestId: string): void {
    this.isDecisionBusy.set(requestId);
  }

  private clearDecisionLoading(requestId: string): void {
    if (this.isDecisionBusy() === requestId) {
      this.isDecisionBusy.set(null);
    }
  }
}
