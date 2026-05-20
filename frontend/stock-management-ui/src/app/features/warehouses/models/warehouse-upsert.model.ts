export interface WarehouseUpsert {
  name: string;
  code: string;
  description: string | null;
  address: string | null;
  isActive: boolean;
}
