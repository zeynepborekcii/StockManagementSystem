import { FEATURE_ACCESS } from '../core/constants/access-control';
import { NavigationItem } from '../core/models/navigation-item.model';

export const ADMIN_NAVIGATION: NavigationItem[] = [
  { labelKey: 'sidebar.menu.dashboard', icon: 'pi pi-home', route: '/dashboard', roles: FEATURE_ACCESS.dashboard },
  { labelKey: 'sidebar.menu.users', icon: 'pi pi-users', route: '/users', roles: FEATURE_ACCESS.users },
  { labelKey: 'sidebar.menu.warehouses', icon: 'pi pi-building', route: '/warehouses', roles: FEATURE_ACCESS.warehouses },
  { labelKey: 'sidebar.menu.customers', icon: 'pi pi-address-book', route: '/customers', roles: FEATURE_ACCESS.customers },
  { labelKey: 'sidebar.menu.suppliers', icon: 'pi pi-truck', route: '/suppliers', roles: FEATURE_ACCESS.suppliers },
  { labelKey: 'sidebar.menu.categories', icon: 'pi pi-tags', route: '/categories', roles: FEATURE_ACCESS.categories },
  { labelKey: 'sidebar.menu.products', icon: 'pi pi-box', route: '/products', roles: FEATURE_ACCESS.products },
  { labelKey: 'sidebar.menu.warehouseStocks', icon: 'pi pi-warehouse', route: '/warehouse-stocks', roles: FEATURE_ACCESS.warehouseStocks },
  { labelKey: 'sidebar.menu.stockMovements', icon: 'pi pi-arrow-right-arrow-left', route: '/stock-movements', roles: FEATURE_ACCESS.stockMovements },
  {
    labelKey: 'sidebar.menu.invoices',
    icon: 'pi pi-receipt',
    roles: FEATURE_ACCESS.invoices,
    children: [
      { labelKey: 'sidebar.menu.salesInvoices', icon: 'pi pi-file-export', route: '/invoices/sales', roles: FEATURE_ACCESS.salesInvoices },
      { labelKey: 'sidebar.menu.purchaseInvoices', icon: 'pi pi-file-import', route: '/invoices/purchase', roles: FEATURE_ACCESS.purchaseInvoices }
    ]
  },
  { labelKey: 'sidebar.menu.replenishment', icon: 'pi pi-send', route: '/replenishment', roles: FEATURE_ACCESS.replenishment },
  { labelKey: 'sidebar.menu.notifications', icon: 'pi pi-bell', route: '/notifications', roles: FEATURE_ACCESS.notifications },
  { labelKey: 'sidebar.menu.profile', icon: 'pi pi-user', route: '/profile', roles: FEATURE_ACCESS.profile }
];
