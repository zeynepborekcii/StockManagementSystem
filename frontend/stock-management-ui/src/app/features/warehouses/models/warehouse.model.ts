export interface Warehouse {
  id: string;
  name: string;
  code: string;
  description: string | null;
  address: string | null;
  isActive: boolean;
}
