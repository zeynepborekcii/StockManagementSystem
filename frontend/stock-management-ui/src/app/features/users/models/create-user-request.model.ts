import { AppRole } from '../../../core/constants/roles';

export interface CreateUserRequest {
  email: string;
  password: string;
  firstName: string | null;
  lastName: string | null;
  roles: AppRole[];
  assignedWarehouseIds: string[];
}
