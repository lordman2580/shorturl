export type Env = {
  // vars
  ORIGIN_URL: string;
  JWT_ISSUER: string;
  JWT_AUDIENCE: string;

  // secrets
  JWT_SIGNING_KEY: string;
  GATEWAY_SHARED_SECRET: string;

  // optional bindings (P3)
  SHORTLINK_KV?: KVNamespace;
};

export type AuthenticatedClaims = {
  sub: string;
  email?: string;
  role?: 'admin' | 'free_user' | 'paid_user';
};
