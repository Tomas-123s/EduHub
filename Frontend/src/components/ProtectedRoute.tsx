import { Navigate } from 'react-router-dom';
import { getDefaultRouteForSession, useAuth } from '../context/AuthContext';
import type { AccountType } from '../types/api';
import type { ReactNode } from 'react';

interface ProtectedRouteProps {
  children: ReactNode;
  allowedAccountTypes?: AccountType[];
  requirePlatformAdmin?: boolean;
}

export function ProtectedRoute({
  children,
  allowedAccountTypes,
  requirePlatformAdmin = false,
}: ProtectedRouteProps) {
  const { isAuthenticated, session, isPlatformAdmin } = useAuth();

  if (!isAuthenticated || !session) {
    return <Navigate to="/login" replace />;
  }

  if (requirePlatformAdmin && !isPlatformAdmin) {
    return <Navigate to={getDefaultRouteForSession(session)} replace />;
  }

  if (
    allowedAccountTypes &&
    !isPlatformAdmin &&
    !allowedAccountTypes.includes(session.account.accountType)
  ) {
    return <Navigate to={getDefaultRouteForSession(session)} replace />;
  }

  return <>{children}</>;
}
