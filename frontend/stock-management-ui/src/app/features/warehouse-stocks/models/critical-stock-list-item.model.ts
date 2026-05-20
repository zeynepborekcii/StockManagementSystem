export interface CriticalStockListItem {
  id: string;
  productId: string;
  productName: string;
  sku: string;
  categoryName: string | null;
  warehouseId: string;
  warehouseName: string;
  warehouseCode: string | null;
  quantityOnHand: number;
  availableQuantity: number;
  criticalThreshold: number | null;
  isCritical: boolean;
}
