export interface TransferRequestCreate {
  productId: string;
  targetWarehouseId: string;
  sourceWarehouseId: string;
  requestedQuantity: number;
  note: string | null;
}
