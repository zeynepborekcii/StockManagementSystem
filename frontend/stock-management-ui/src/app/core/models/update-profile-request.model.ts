export interface UpdateProfileRequest {
  email: string;
  firstName: string | null;
  lastName: string | null;
  avatarUrl: string | null;
}
