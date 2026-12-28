import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { apiRequest, loadStoredSession, saveSession, setSessionListener } from '../api/client';
import type {
  AccountResponse,
  AuthResponse,
  RegisterPayload,
  RegisterResponse,
} from '../types/api';

interface AuthContextValue {
  session: AuthResponse | null;
  account: AccountResponse | null;
  globalRoles: string[];
  isPlatformAdmin: boolean;
  isAuthenticated: boolean;
  login: (phone: string, password: string) => Promise<AuthResponse>;
  register: (payload: RegisterPayload) => Promise<RegisterResponse>;
  verifyEmail: (email: string, code: string) => Promise<AuthResponse>;
  resendVerification: (email: string) => Promise<{ message: string }>;
  forgotPassword: (email: string) => Promise<{ message: string }>;
  resetPassword: (email: string, code: string, newPassword: string) => Promise<{ message: string }>;
  applySession: (auth: AuthResponse) => void;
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

  async function register(payload: RegisterPayload): Promise<RegisterResponse> {
    return await apiRequest<RegisterResponse>('/api/auth/register', {
      method: 'POST',
      skipAuth: true,
      skipRefresh: true,
      body: JSON.stringify(payload),
    });
  }

  async function verifyEmail(email: string, code: string): Promise<AuthResponse> {
    const result = await apiRequest<AuthResponse>('/api/auth/verify-email', {
      method: 'POST',
      skipAuth: true,
      skipRefresh: true,
      body: JSON.stringify({ email, code }),
    });
    saveSession(result);
    setSession(result);
    return result;
  }

  async function resendVerification(email: string): Promise<{ message: string }> {
    return await apiRequest<{ message: string }>('/api/auth/resend-verification', {
      method: 'POST',
      skipAuth: true,
      skipRefresh: true,
      body: JSON.stringify({ email }),
    });
  }

  async function forgotPassword(email: string): Promise<{ message: string }> {
    return await apiRequest<{ message: string }>('/api/auth/forgot-password', {
      method: 'POST',
      skipAuth: true,
      skipRefresh: true,
      body: JSON.stringify({ email }),
    });
  }

  async function resetPassword(
    email: string,
    code: string,
    newPassword: string,
  ): Promise<{ message: string }> {
    return await apiRequest<{ message: string }>('/api/auth/reset-password', {
      method: 'POST',
      skipAuth: true,
      skipRefresh: true,
      body: JSON.stringify({ email, code, newPassword }),
    });
  }

  function applySession(auth: AuthResponse): void {
    saveSession(auth);
    setSession(auth);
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
        verifyEmail,
        resendVerification,
        forgotPassword,
        resetPassword,
        applySession,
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
