import { Injectable, inject } from '@angular/core';
import { TranslationService } from '../../../core/services/translation.service';
import { Notification, NotificationView } from '../models/notification.model';

@Injectable({
  providedIn: 'root'
})
export class NotificationPresentationService {
  private readonly translationService = inject(TranslationService);

  present(notification: Notification): NotificationView {
    this.translationService.currentLanguage();

    const typeKey = this.resolveTypeKey(notification.type);
    const productName = notification.productName?.trim() || this.translationService.translate('common.table.product');
    const warehouseName = notification.warehouseName?.trim() || this.translationService.translate('common.table.warehouse');

    return {
      ...notification,
      typeKey,
      displayTitle: this.resolveTitle(notification, typeKey),
      displayMessage: this.resolveMessage(notification, typeKey, productName, warehouseName)
    };
  }

  getTypeLabel(notification: Pick<NotificationView, 'typeKey'>): string {
    return this.translationService.translate(`notifications.types.${notification.typeKey}`);
  }

  getTypeSeverity(
    notification: Pick<NotificationView, 'typeKey'>
  ): 'info' | 'warn' | 'danger' | 'success' | 'secondary' | 'contrast' {
    switch (notification.typeKey) {
      case 'criticalStockAlert':
        return 'danger';
      case 'criticalStockResolved':
        return 'success';
      case 'replenishmentRequest':
        return 'warn';
      case 'initialStockAdded':
      case 'stockIn':
      case 'purchaseDelivered':
        return 'success';
      case 'stockOut':
        return 'warn';
      case 'stockMovement':
        return 'info';
      case 'system':
        return 'contrast';
      default:
        return 'secondary';
    }
  }

  private resolveTitle(
    notification: Notification,
    typeKey: NotificationView['typeKey']
  ): string {
    const rawTitle = notification.title?.trim();
    const localizedTitle = this.resolveKnownLocalizedTitle(rawTitle, typeKey);

    if (localizedTitle) {
      return localizedTitle;
    }

    const typeBasedTitle = this.resolveTypeBasedTitle(typeKey);

    if (typeBasedTitle) {
      return typeBasedTitle;
    }

    return this.translationService.translate('notifications.content.general.title');
  }

  private resolveMessage(
    notification: Notification,
    typeKey: NotificationView['typeKey'],
    productName: string,
    warehouseName: string
  ): string {
    const rawMessage = notification.message?.trim();
    const localizedMessage = this.resolveKnownLocalizedMessage(rawMessage, typeKey, productName, warehouseName);

    if (localizedMessage) {
      return localizedMessage;
    }

    const typeBasedMessage = this.resolveTypeBasedMessage(typeKey, productName, warehouseName);

    if (typeBasedMessage) {
      return typeBasedMessage;
    }

    return this.translationService.translate('notifications.content.general.message');
  }

  private resolveTypeKey(type: number | string): NotificationView['typeKey'] {
    if (typeof type === 'string') {
      const normalized = type.charAt(0).toLowerCase() + type.slice(1);

      if (
        normalized === 'general' ||
        normalized === 'lowStock' ||
        normalized === 'criticalStockAlert' ||
        normalized === 'criticalStockResolved' ||
        normalized === 'replenishmentRequest' ||
        normalized === 'stockMovement' ||
        normalized === 'initialStockAdded' ||
        normalized === 'stockIn' ||
        normalized === 'stockOut' ||
        normalized === 'purchaseDelivered' ||
        normalized === 'system'
      ) {
        return normalized === 'lowStock' ? 'criticalStockAlert' : normalized;
      }
    }

    switch (Number(type)) {
      case 2:
        return 'criticalStockAlert';
      case 3:
        return 'replenishmentRequest';
      case 4:
        return 'stockMovement';
      case 5:
        return 'system';
      case 6:
        return 'initialStockAdded';
      case 7:
        return 'stockIn';
      case 8:
        return 'stockOut';
      case 9:
        return 'criticalStockResolved';
      case 10:
        return 'purchaseDelivered';
      default:
        return 'general';
    }
  }

  private resolveKnownLocalizedTitle(
    rawTitle: string | undefined,
    typeKey: NotificationView['typeKey']
  ): string | null {
    if (!rawTitle) {
      return null;
    }

    const normalizedTitle = rawTitle.toLocaleLowerCase('en-US');

    switch (normalizedTitle) {
      case 'critical stock reached':
      case 'critical stock alert':
        return this.translationService.translate('notifications.content.lowStockReached.title');
      case 'critical stock resolved':
        return this.translationService.translate('notifications.content.lowStockResolved.title');
      case 'initial stock added':
        return this.translationService.translate('notifications.content.initialStockAdded.title');
      case 'stock added':
        return this.translationService.translate('notifications.content.stockIn.title');
      case 'stock removed':
        return this.translationService.translate('notifications.content.stockOut.title');
      case 'transfer request created':
        return this.translationService.translate('notifications.content.transferRequestCreated.title');
      case 'purchase request created':
        return this.translationService.translate('notifications.content.purchaseRequestCreated.title');
      case 'transfer request approved':
        return this.translationService.translate('notifications.content.transferRequestApproved.title');
      case 'purchase request approved':
        return this.translationService.translate('notifications.content.purchaseRequestApproved.title');
      case 'transfer request completed':
        return this.translationService.translate('notifications.content.transferRequestCompleted.title');
      case 'transfer completed':
        return this.translationService.translate('notifications.content.directTransferCompleted.title');
      case 'stock received for approved purchase':
        return this.translationService.translate('notifications.content.purchaseDelivered.title');
      default:
        return null;
    }
  }

  private resolveKnownLocalizedMessage(
    rawMessage: string | undefined,
    typeKey: NotificationView['typeKey'],
    productName: string,
    warehouseName: string
  ): string | null {
    if (!rawMessage) {
      return null;
    }

    const normalizedMessage = rawMessage.toLocaleLowerCase('en-US');

    if (typeKey === 'criticalStockAlert') {
      if (normalizedMessage.includes('reached critical stock')) {
        return this.translationService.translate('notifications.content.lowStockReached.message', {
          productName,
          warehouseName
        });
      }

      if (normalizedMessage.includes('no longer at critical stock')) {
        return this.translationService.translate('notifications.content.lowStockResolved.message', {
          productName,
          warehouseName
        });
      }

      if (normalizedMessage.includes('is at critical stock')) {
        return this.translationService.translate('notifications.content.lowStockReached.message', {
          productName,
          warehouseName
        });
      }
    }

    if (normalizedMessage.includes('received initial stock')) {
      return this.translationService.translate('notifications.content.initialStockAdded.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage.includes('stock was increased')) {
      return this.translationService.translate('notifications.content.stockIn.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage.includes('stock was reduced')) {
      return this.translationService.translate('notifications.content.stockOut.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage === 'a transfer request was submitted and is waiting for superadmin approval.') {
      return this.translationService.translate('notifications.content.transferRequestCreated.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage === 'a purchase request was submitted and is waiting for superadmin approval.') {
      return this.translationService.translate('notifications.content.purchaseRequestCreated.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage === 'the transfer request was approved and transfer processing has started.') {
      return this.translationService.translate('notifications.content.transferRequestApproved.message', {
        productName,
        warehouseName
      });
    }

    if (
      normalizedMessage === 'the purchase request was approved. stock should be received later through a normal stock-in operation.' ||
      normalizedMessage === 'your purchase request was approved. stock has not been updated yet. stock-in will happen when the goods are received.'
    ) {
      return this.translationService.translate('notifications.content.purchaseRequestApproved.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage === 'the approved transfer request was completed and stock was moved automatically.') {
      return this.translationService.translate('notifications.content.transferRequestCompleted.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage === 'a superadmin completed an inter-warehouse stock transfer.') {
      return this.translationService.translate('notifications.content.directTransferCompleted.message', {
        productName,
        warehouseName
      });
    }

    if (normalizedMessage === 'an approved purchase request was marked as delivered after stock-in was recorded.') {
      return this.translationService.translate('notifications.content.purchaseDelivered.message', {
        productName,
        warehouseName
      });
    }

    return null;
  }

  private resolveTypeBasedTitle(typeKey: NotificationView['typeKey']): string | null {
    switch (typeKey) {
      case 'criticalStockAlert':
        return this.translationService.translate('notifications.content.lowStockReached.title');
      case 'criticalStockResolved':
        return this.translationService.translate('notifications.content.lowStockResolved.title');
      case 'replenishmentRequest':
        return this.translationService.translate('notifications.content.replenishmentRequest.title');
      case 'stockMovement':
        return this.translationService.translate('notifications.content.stockMovement.title');
      case 'initialStockAdded':
        return this.translationService.translate('notifications.content.initialStockAdded.title');
      case 'stockIn':
        return this.translationService.translate('notifications.content.stockIn.title');
      case 'stockOut':
        return this.translationService.translate('notifications.content.stockOut.title');
      case 'purchaseDelivered':
        return this.translationService.translate('notifications.content.purchaseDelivered.title');
      case 'system':
        return this.translationService.translate('notifications.content.system.title');
      case 'general':
      default:
        return this.translationService.translate('notifications.content.general.title');
    }
  }

  private resolveTypeBasedMessage(
    typeKey: NotificationView['typeKey'],
    productName: string,
    warehouseName: string
  ): string | null {
    switch (typeKey) {
      case 'criticalStockAlert':
        return this.translationService.translate('notifications.content.lowStockReached.message', {
          productName,
          warehouseName
        });
      case 'criticalStockResolved':
        return this.translationService.translate('notifications.content.lowStockResolved.message', {
          productName,
          warehouseName
        });
      case 'replenishmentRequest':
        return this.translationService.translate('notifications.content.replenishmentRequest.message', {
          productName,
          warehouseName
        });
      case 'stockMovement':
        return this.translationService.translate('notifications.content.stockMovement.message', {
          productName,
          warehouseName
        });
      case 'initialStockAdded':
        return this.translationService.translate('notifications.content.initialStockAdded.message', {
          productName,
          warehouseName
        });
      case 'stockIn':
        return this.translationService.translate('notifications.content.stockIn.message', {
          productName,
          warehouseName
        });
      case 'stockOut':
        return this.translationService.translate('notifications.content.stockOut.message', {
          productName,
          warehouseName
        });
      case 'purchaseDelivered':
        return this.translationService.translate('notifications.content.purchaseDelivered.message', {
          productName,
          warehouseName
        });
      case 'system':
        return this.translationService.translate('notifications.content.system.message');
      case 'general':
      default:
        return this.translationService.translate('notifications.content.general.message');
    }
  }
}
