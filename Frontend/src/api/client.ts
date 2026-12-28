import type { AuthResponse } from '../types/api';

const STORAGE_KEY = 'eduhub_auth_session';

export const API_BASE_URL = (
  import.meta.env.VITE_API_BASE_URL as string | undefined
)?.replace(/\/+$/, '') || 'https://localhost:7119';

export class ApiError extends Error {
  status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
    this.name = 'ApiError';
  }
}

export function loadStoredSession(): AuthResponse | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    return JSON.parse(raw) as AuthResponse;
  } catch {
    return null;
  }
}

export function saveSession(session: AuthResponse | null): void {
  if (!session) {
    localStorage.removeItem(STORAGE_KEY);
    return;
  }
  localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
}

type SessionListener = (session: AuthResponse | null) => void;
let sessionListener: SessionListener | null = null;

export function setSessionListener(listener: SessionListener | null): void {
  sessionListener = listener;
}

let activeRefreshPromise: Promise<AuthResponse | null> | null = null;

async function tryRefreshSession(): Promise<AuthResponse | null> {
  if (activeRefreshPromise) {
    return activeRefreshPromise;
  }

  const current = loadStoredSession();
  if (!current?.refreshToken) {
    return null;
  }

  activeRefreshPromise = (async () => {
    try {
      const response = await fetch(`${API_BASE_URL}/api/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken: current.refreshToken }),
      });

      if (!response.ok) {
        saveSession(null);
        sessionListener?.(null);
        return null;
      }

      const refreshed = (await response.json()) as AuthResponse;
      saveSession(refreshed);
      sessionListener?.(refreshed);
      return refreshed;
    } catch {
      return null;
    } finally {
      activeRefreshPromise = null;
    }
  })();

  return activeRefreshPromise;
}

export interface RequestOptions extends RequestInit {
  skipAuth?: boolean;
  skipRefresh?: boolean;
}

export async function apiRequest<T>(
  path: string,
  options: RequestOptions = {},
): Promise<T> {
  const { skipAuth = false, skipRefresh = false, headers: customHeaders, ...rest } = options;

  const headers = new Headers(customHeaders);
  if (!(rest.body instanceof FormData) && rest.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  const session = loadStoredSession();
  if (!skipAuth && session?.token) {
    headers.set('Authorization', `Bearer ${session.token}`);
  }

  let response = await fetch(`${API_BASE_URL}${path}`, {
    ...rest,
    headers,
  });

  if (response.status === 401 && !skipAuth && !skipRefresh && session?.refreshToken) {
    const refreshed = await tryRefreshSession();
    if (refreshed?.token) {
      headers.set('Authorization', `Bearer ${refreshed.token}`);
      response = await fetch(`${API_BASE_URL}${path}`, {
        ...rest,
        headers,
      });
    }
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const text = await response.text();
  let data: unknown = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = text;
    }
  }

  if (!response.ok) {
    const message =
      typeof data === 'object' && data !== null && 'error' in data
        ? String((data as { error: unknown }).error)
        : `حدث خطأ في الاتصال (${response.status})`;
    throw new ApiError(response.status, message);
  }

  return data as T;
}
