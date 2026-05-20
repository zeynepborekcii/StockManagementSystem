import { CurrentUser } from './current-user.model';

export interface AuthSession {
  accessToken: string;
  expiresAtUtc: string;
  user: CurrentUser;
}
