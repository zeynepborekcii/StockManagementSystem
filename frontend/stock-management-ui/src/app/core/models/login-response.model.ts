import { ApiUserProfile } from './api-user-profile.model';

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: ApiUserProfile;
}
