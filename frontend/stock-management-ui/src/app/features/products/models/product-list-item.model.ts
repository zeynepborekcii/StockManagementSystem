import { Product } from './product.model';

export interface ProductListItem extends Product {
  warehouseCount: number;
  lowestWarehouseQuantity: number | null;
  totalQuantityOnHand: number;
  totalAvailableQuantity: number;
  criticalWarehouseCount: number;
  isCritical: boolean;
  stockBreakdownSummary: Array<{
    warehouseId: string;
    warehouseName: string;
    availableQuantity: number;
  }>;
}
