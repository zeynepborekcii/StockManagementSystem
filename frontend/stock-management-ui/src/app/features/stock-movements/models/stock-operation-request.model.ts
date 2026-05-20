export type StockOperationTypeValue = 0 | 1 | 2;

export interface StockOperationRequest {
  productId: string;
  warehouseId: string;
  quantity: number;
  description: string | null;
  operationType: StockOperationTypeValue;
  customerId: string | null;
  supplierId: string | null;
  lines: StockOperationLineRequest[];
}

export interface StockOperationLineRequest {
  warehouseId: string;
  productId: string;
  quantity: number;
}
