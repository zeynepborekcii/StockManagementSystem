export interface ApiUserProfile {
  id: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  avatarUrl: string | null;
  roles: string[];
  assignedWarehouseIds: string[];
  isActive: boolean;
}
