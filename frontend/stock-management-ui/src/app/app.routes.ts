import { Routes } from '@angular/router';
import { FEATURE_ACCESS } from './core/constants/access-control';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { ForgotPasswordPageComponent } from './features/auth/pages/forgot-password-page/forgot-password-page.component';
import { LoginPageComponent } from './features/auth/pages/login-page/login-page.component';
import { ResetPasswordPageComponent } from './features/auth/pages/reset-password-page/reset-password-page.component';
import { CategoriesPageComponent } from './features/categories/pages/categories-page/categories-page.component';
import { DashboardPageComponent } from './features/dashboard/pages/dashboard-page/dashboard-page.component';
import { NotificationDetailPageComponent } from './features/notifications/pages/notification-detail-page/notification-detail-page.component';
import { NotificationsPageComponent } from './features/notifications/pages/notifications-page/notifications-page.component';
import { ProductsPageComponent } from './features/products/pages/products-page/products-page.component';
import { ProfilePageComponent } from './features/profile/pages/profile-page/profile-page.component';
import { PurchaseRequestPageComponent } from './features/replenishment/pages/purchase-request-page/purchase-request-page.component';
import { ReplenishmentPageComponent } from './features/replenishment/pages/replenishment-page/replenishment-page.component';
import { TransferRequestPageComponent } from './features/replenishment/pages/transfer-request-page/transfer-request-page.component';
import { StockMovementsPageComponent } from './features/stock-movements/pages/stock-movements-page/stock-movements-page.component';
import { UsersPageComponent } from './features/users/pages/users-page/users-page.component';
import { WarehousesPageComponent } from './features/warehouses/pages/warehouses-page/warehouses-page.component';
import { WarehouseStocksPageComponent } from './features/warehouse-stocks/pages/warehouse-stocks-page/warehouse-stocks-page.component';
import { AppShellComponent } from './layout/components/app-shell/app-shell.component';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard'
  },
  {
    path: 'auth/login',
    component: LoginPageComponent
  },
  {
    path: 'auth/forgot-password',
    component: ForgotPasswordPageComponent
  },
  {
    path: 'auth/reset-password',
    component: ResetPasswordPageComponent
  },
  {
    path: '',
    component: AppShellComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'dashboard',
        component: DashboardPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.dashboard }
      },
      {
        path: 'users',
        component: UsersPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.users }
      },
      {
        path: 'warehouses',
        component: WarehousesPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.warehouses }
      },
      {
        path: 'customers',
        loadComponent: () =>
          import('./features/customers/pages/customers-page/customers-page.component').then(
            (module) => module.CustomersPageComponent
          ),
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.customers }
      },
      {
        path: 'suppliers',
        loadComponent: () =>
          import('./features/suppliers/pages/suppliers-page/suppliers-page.component').then(
            (module) => module.SuppliersPageComponent
          ),
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.suppliers }
      },
      {
        path: 'categories',
        component: CategoriesPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.categories }
      },
      {
        path: 'products',
        component: ProductsPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.products }
      },
      {
        path: 'warehouse-stocks',
        component: WarehouseStocksPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.warehouseStocks }
      },
      {
        path: 'stock-movements',
        component: StockMovementsPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.stockMovements }
      },
      {
        path: 'invoices/sales',
        loadComponent: () =>
          import('./features/invoices/pages/sales-invoices-page/sales-invoices-page.component').then(
            (module) => module.SalesInvoicesPageComponent
          ),
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.salesInvoices }
      },
      {
        path: 'invoices/purchase',
        loadComponent: () =>
          import('./features/invoices/pages/purchase-invoices-page/purchase-invoices-page.component').then(
            (module) => module.PurchaseInvoicesPageComponent
          ),
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.purchaseInvoices }
      },
      {
        path: 'replenishment/purchase',
        component: PurchaseRequestPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.replenishmentPurchase }
      },
      {
        path: 'replenishment/transfer',
        component: TransferRequestPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.replenishmentTransfer }
      },
      {
        path: 'replenishment',
        component: ReplenishmentPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.replenishment }
      },
      {
        path: 'notifications/:id',
        component: NotificationDetailPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.notifications }
      },
      {
        path: 'notifications',
        component: NotificationsPageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.notifications }
      },
      {
        path: 'profile',
        component: ProfilePageComponent,
        canActivate: [roleGuard],
        data: { roles: FEATURE_ACCESS.profile }
      }
    ]
  },
  {
    path: '**',
    redirectTo: ''
  }
];
