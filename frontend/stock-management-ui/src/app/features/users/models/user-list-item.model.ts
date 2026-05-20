import { AppRole } from '../../../core/constants/roles';
import { Warehouse } from '../../warehouses/models/warehouse.model';

export interface UserListItem {
  id: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  roles: AppRole[];
  assignedWarehouseIds: string[];
  assignedWarehouses: Pick<Warehouse, 'id' | 'name' | 'code'>[];
  isActive: boolean;
}
