export interface PurchaseRequestCreate {
  productId: string;
  targetWarehouseId: string;
  supplierId?: string | null;
  requestedQuantity: number;
  note: string | null;
}
