export interface CategoryUpsert {
  name: string;
  description: string | null;
  vatRate: number;
  isActive: boolean;
}
