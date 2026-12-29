import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import type { Permission, Role, UserAccountLookupResult } from '../../types/api';

export function AdminRolesPage() {
  const [roles, setRoles] = useState<Role[]>([]);
  const [permissions, setPermissions] = useState<Permission[]>([]);
  const [userAccountId, setUserAccountId] = useState('');
  const [accountSearch, setAccountSearch] = useState('');
  const [accountSuggestions, setAccountSuggestions] = useState<UserAccountLookupResult[]>([]);
  const [showAccountSuggestions, setShowAccountSuggestions] = useState(false);
  const [roleId, setRoleId] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    try {
      const [r, p] = await Promise.all([
        apiRequest<Role[]>('/api/admin/roles'),
        apiRequest<Permission[]>('/api/admin/permissions'),
      ]);
      setRoles(r);
      setPermissions(p);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل الأدوار والصلاحيات.');
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    if (!showAccountSuggestions || !accountSearch.trim()) {
      setAccountSuggestions([]);
      return;
    }
    const timer = window.setTimeout(() => {
      void apiRequest<UserAccountLookupResult[]>(
        `/api/admin/roles/accounts/lookup?search=${encodeURIComponent(accountSearch.trim())}`,
      ).then(setAccountSuggestions).catch(() => setAccountSuggestions([]));
    }, 250);
    return () => window.clearTimeout(timer);
  }, [accountSearch, showAccountSuggestions]);

  async function handleAssign(e: FormEvent) {
    e.preventDefault();
    if (!userAccountId || !roleId) {
      setError('اختار الحساب والدور من القوائم قبل التعيين.');
      return;
    }
    setError('');
    setSuccess('');
    try {
      await apiRequest('/api/admin/roles/assignments', {
        method: 'POST',
        body: JSON.stringify({
          userAccountId: Number(userAccountId),
          roleId: Number(roleId),
        }),
      });
      setSuccess('تم تعيين الدور العالمي بنجاح.');
      setUserAccountId('');
      setAccountSearch('');
      setRoleId('');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تعيين الدور.');
    }
  }

  return (
    <div className="space-y-6">
      <AlertBanner type="error" message={error} />
      <AlertBanner type="success" message={success} />

      <form
        onSubmit={handleAssign}
        className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4"
      >
        <h2 className="text-lg font-extrabold text-slate-900">تعيين دور عالمي لحساب</h2>
        <div className="flex flex-col sm:flex-row gap-3">
          <div className="relative flex-1">
            <input
              type="text"
              required
              value={accountSearch}
              onFocus={() => setShowAccountSuggestions(true)}
              onChange={(event) => {
                setAccountSearch(event.target.value);
                setUserAccountId('');
                setShowAccountSuggestions(true);
              }}
              placeholder="ابحث عن الحساب بالاسم أو ID"
              className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-sm"
            />
            {showAccountSuggestions && accountSuggestions.length > 0 && (
              <div className="absolute z-20 mt-1 max-h-64 w-full overflow-auto rounded-xl border border-slate-200 bg-white shadow-lg">
                {accountSuggestions.map((account) => (
                  <button
                    key={account.userAccountId}
                    type="button"
                    onClick={() => {
                      setUserAccountId(String(account.userAccountId));
                      setAccountSearch(`${account.fullName} (${account.accountType})`);
                      setAccountSuggestions([]);
                      setShowAccountSuggestions(false);
                    }}
                    className="flex w-full items-center justify-between gap-3 px-3.5 py-2.5 text-right text-sm hover:bg-blue-50"
                  >
                    <span className="font-semibold">{account.fullName} <span className="text-xs font-normal text-slate-500">({account.accountType})</span></span>
                    <span className="shrink-0 text-xs text-slate-500">Account #{account.userAccountId} · Person #{account.personId}</span>
                  </button>
                ))}
              </div>
            )}
            <input type="hidden" required value={userAccountId} />
          </div>
          <select
            required
            value={roleId}
            onChange={(event) => setRoleId(event.target.value)}
            className="flex-1 rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm"
          >
            <option value="">اختار الدور العام</option>
            {roles.filter((role) => role.scope === 'Global' && role.isActive).map((role) => (
              <option key={role.roleId} value={role.roleId}>{role.name} (#{role.roleId})</option>
            ))}
          </select>
          <button
            type="submit"
            className="rounded-xl bg-blue-600 text-white px-5 py-2 text-sm font-bold hover:bg-blue-700 cursor-pointer"
          >
            تعيين الدور
          </button>
        </div>
      </form>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="bg-white rounded-2xl border border-slate-200 p-6">
          <h3 className="text-base font-extrabold text-slate-900 mb-4">الأدوار (Roles)</h3>
          <div className="space-y-2">
            {roles.map((r) => (
              <div
                key={r.roleId}
                className="rounded-xl border border-slate-200 p-3 flex items-center justify-between text-sm"
              >
                <div>
                  <span className="font-extrabold text-slate-900">{r.name}</span>{' '}
                  <span className="text-xs text-slate-500">({r.scope} • #{r.roleId})</span>
                </div>
                <StatusBadge status={r.isActive ? 'Active' : 'Cancelled'} />
              </div>
            ))}
          </div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-6">
          <h3 className="text-base font-extrabold text-slate-900 mb-4">الصلاحيات (Permissions)</h3>
          <div className="space-y-2 max-h-96 overflow-y-auto">
            {permissions.map((p) => (
              <div
                key={p.permissionId}
                className="rounded-xl border border-slate-200 p-3 text-sm"
              >
                <div className="font-bold text-slate-900">
                  {p.permissionKey}{' '}
                  <span className="text-xs font-normal text-slate-500">(#{p.permissionId})</span>
                </div>
                {p.description && <p className="text-xs text-slate-500 mt-0.5">{p.description}</p>}
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
