import { ROLE_NAMES, AppRole } from './roles';

export const FEATURE_ACCESS = {
  dashboard: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  users: [ROLE_NAMES.superAdmin],
  warehouses: [ROLE_NAMES.superAdmin],
  customers: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin],
  suppliers: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin],
  categories: [ROLE_NAMES.superAdmin],
  products: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  warehouseStocks: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  stockMovements: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  invoices: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  salesInvoices: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  purchaseInvoices: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  replenishment: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  replenishmentPurchase: [ROLE_NAMES.admin, ROLE_NAMES.user],
  replenishmentTransfer: [ROLE_NAMES.superAdmin],
  notifications: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user],
  profile: [ROLE_NAMES.superAdmin, ROLE_NAMES.admin, ROLE_NAMES.user]
} satisfies Record<string, AppRole[]>;

export type AppFeature = keyof typeof FEATURE_ACCESS;
