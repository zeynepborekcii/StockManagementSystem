export const ROLE_NAMES = {
  superAdmin: 'SuperAdmin',
  admin: 'Admin',
  user: 'User'
} as const;

export type AppRole = (typeof ROLE_NAMES)[keyof typeof ROLE_NAMES];
