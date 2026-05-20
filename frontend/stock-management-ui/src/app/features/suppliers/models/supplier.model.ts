export interface Supplier {
  id: string;
  name: string;
  contactPerson: string | null;
  phone: string | null;
  email: string | null;
  taxNumber: string | null;
  address: string | null;
  notes: string | null;
  isActive: boolean;
  createdOnUtc: string;
}
