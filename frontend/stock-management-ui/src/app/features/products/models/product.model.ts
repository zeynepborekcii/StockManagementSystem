export interface Product {
  id: string;
  name: string;
  categoryId: string;
  categoryName: string | null;
  sku: string;
  barcode: string | null;
  description: string | null;
  brand: string | null;
  color: string | null;
  size: string | null;
  dimension: string | null;
  criticalStockLevel: number;
  unitPrice: number;
  vatRate: number;
  isActive: boolean;
  imageUrl: string | null;
  imageSource: string | null;
  imageFileName: string | null;
  note: string | null;
}
