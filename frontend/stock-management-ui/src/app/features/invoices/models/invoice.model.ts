import { InvoiceLine } from './invoice-line.model';

export interface Invoice {
  id: string;
  invoiceNumber: string;
  type: number;
  customerId: string | null;
  customerName: string | null;
  supplierId: string | null;
  supplierName: string | null;
  warehouseId: string;
  warehouseName: string | null;
  warehouseCode: string | null;
  invoiceDate: string;
  subtotal: number;
  vatTotal: number;
  grandTotal: number;
  notes: string | null;
  createdByUserId: string | null;
  createdByEmail: string | null;
  createdOnUtc: string;
  lines: InvoiceLine[];
}
