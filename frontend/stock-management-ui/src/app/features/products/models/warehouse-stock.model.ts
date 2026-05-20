export interface WarehouseStock {
  id: string;
  productId: string;
  productName: string | null;
  productSku: string | null;
  warehouseId: string;
  warehouseName: string | null;
  warehouseCode: string | null;
  quantityOnHand: number;
  quantityReserved: number;
  availableQuantity: number;
  lastCountedOnUtc: string | null;
}
