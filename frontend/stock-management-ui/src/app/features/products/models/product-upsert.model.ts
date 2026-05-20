export interface ProductUpsert {
  name: string;
  categoryId: string;
  sku: string;
  criticalStockLevel: number;
  unitPrice: number;
  isActive: boolean;
  barcode: string | null;
  description: string | null;
  brand: string | null;
  color: string | null;
  size: string | null;
  dimension: string | null;
  imageUrl: string | null;
  note: string | null;
}
