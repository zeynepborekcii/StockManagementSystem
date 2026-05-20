export interface DashboardStockMovement {
  id: string;
  productId: string;
  productName: string | null;
  productSku: string | null;
  warehouseId: string;
  warehouseName: string | null;
  warehouseCode: string | null;
  movementType: number | string;
  quantity: number;
  description: string | null;
  createdByUserId: string | null;
  createdByEmail: string | null;
  timestampUtc: string;
}
