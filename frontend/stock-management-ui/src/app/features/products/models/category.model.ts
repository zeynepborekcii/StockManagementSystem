export interface Category {
  id: string;
  name: string;
  description: string | null;
  vatRate: number;
  isActive: boolean;
}
