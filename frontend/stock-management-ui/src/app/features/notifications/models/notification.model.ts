export interface Notification {
  id: string;
  productId: string | null;
  productName: string | null;
  warehouseId: string | null;
  warehouseName: string | null;
  type: number | string;
  title: string;
  message: string;
  redirectUrl: string | null;
  isRead: boolean;
  createdOnUtc: string;
}

export interface NotificationView extends Notification {
  displayTitle: string;
  displayMessage: string;
  typeKey:
    | 'general'
    | 'criticalStockAlert'
    | 'criticalStockResolved'
    | 'replenishmentRequest'
    | 'stockMovement'
    | 'initialStockAdded'
    | 'stockIn'
    | 'stockOut'
    | 'purchaseDelivered'
    | 'system';
}
