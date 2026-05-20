export type StockOperationTypeValue = 0 | 1 | 2 | 'Other' | 'Purchase' | 'Sales';

export interface StockMovement {
  id: string;
  productId: string;
  productName: string | null;
  productSku: string | null;
  warehouseId: string;
  warehouseName: string | null;
  warehouseCode: string | null;
  movementType: number;
  operationType: StockOperationTypeValue;
  quantity: number;
  description: string | null;
  createdByUserId: string | null;
  createdByEmail: string | null;
  customerId: string | null;
  customerName: string | null;
  supplierId: string | null;
  supplierName: string | null;
  timestampUtc: string;
}
