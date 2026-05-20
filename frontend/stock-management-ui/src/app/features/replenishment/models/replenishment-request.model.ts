export interface ReplenishmentRequest {
  id: string;
  type: number;
  productId: string;
  productName: string | null;
  productSku: string | null;
  targetWarehouseId: string;
  targetWarehouseName: string | null;
  sourceWarehouseId: string | null;
  sourceWarehouseName: string | null;
  supplierId: string | null;
  supplierName: string | null;
  requestedQuantity: number;
  status: number;
  note: string | null;
  requestedByUserId: string | null;
  requestedByEmail: string | null;
  requestedOnUtc: string;
  approvedByUserId: string | null;
  approvedByEmail: string | null;
  approvedOnUtc: string | null;
}
