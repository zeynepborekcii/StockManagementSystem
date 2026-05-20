import { AppRole } from '../constants/roles';

export interface NavigationItem {
  label?: string;
  labelKey?: string;
  icon: string;
  route?: string;
  roles?: AppRole[];
  children?: NavigationItem[];
}
