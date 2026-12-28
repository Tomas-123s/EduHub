import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { apiRequest, loadStoredSession, saveSession, setSessionListener } from '../api/client';
import type { AccountResponse, AuthResponse, RegisterPayload } from '../types/api';

interface AuthContextValue {
  session: AuthResponse | null;
  account: AccountResponse | null;
  globalRoles: string[];
  isPlatformAdmin: boolean;
  isAuthenticated: boolean;
  login: (phone: string, password: string) => Promise<AuthResponse>;
  register: (payload: RegisterPayload) => Promise<AuthResponse>;
  logout: () => Promise<void>;
  refreshProfile: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<AuthResponse | null>(() => loadStoredSession());

  useEffect(() => {
    setSessionListener((updated) => setSession(updated));
    return () => setSessionListener(null);
  }, []);

  async function login(phone: string, password: string): Promise<AuthResponse> {
    const result = await apiRequest<AuthResponse>('/api/auth/login', {
      method: 'POST',
      skipAuth: true,
      skipRefresh: true,
      body: JSON.stringify({ phone, password }),
    });
    saveSession(result);
    setSession(result);
    return result;
  }

  async function register(payload: RegisterPayload): Promise<AuthResponse> {
    const result = await apiRequest<AuthResponse>('/api/auth/register', {
      method: 'POST',
      skipAuth: true,
      skipRefresh: true,
      body: JSON.stringify(payload),
    });
    saveSession(result);
    setSession(result);
    return result;
  }

  async function logout(): Promise<void> {
    const current = loadStoredSession();
    if (current?.refreshToken) {
      try {
        await apiRequest<void>('/api/auth/logout', {
          method: 'POST',
          skipAuth: true,
          skipRefresh: true,
          body: JSON.stringify({ refreshToken: current.refreshToken }),
        });
      } catch {
        // Proceed with clearing local session even if server revoke fails.
      }
    }
    saveSession(null);
    setSession(null);
  }

  async function refreshProfile(): Promise<void> {
    if (!session?.token) return;
    const updatedAccount = await apiRequest<AccountResponse>('/api/auth/me');
    const next: AuthResponse = { ...session, account: updatedAccount };
    saveSession(next);
    setSession(next);
  }

  const globalRoles = session?.globalRoles ?? [];
  const isPlatformAdmin = globalRoles.includes('PlatformAdmin');

  return (
    <AuthContext.Provider
      value={{
        session,
        account: session?.account ?? null,
        globalRoles,
        isPlatformAdmin,
        isAuthenticated: Boolean(session?.token && session.account),
        login,
        register,
        logout,
        refreshProfile,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return ctx;
}

export function getDefaultRouteForSession(session: AuthResponse): string {
  if (session.globalRoles.includes('PlatformAdmin')) {
    return '/admin';
  }
  switch (session.account.accountType) {
    case 'Teacher':
    case 'Assistant':
      return '/teacher';
    case 'Student':
    default:
      return '/student';
  }
}
