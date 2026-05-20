import { AppRole } from '../constants/roles';

export interface CurrentUser {
  id: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  avatarUrl: string | null;
  roles: AppRole[];
  assignedWarehouseIds: string[];
  isActive: boolean;
}
