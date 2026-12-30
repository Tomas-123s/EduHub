import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiRequest, ApiError } from '../../api/client';
import { AlertBanner } from '../../components/AlertBanner';
import { StatusBadge } from '../../components/StatusBadge';
import { getPermissionDescription, getPermissionName, getRoleName, getRoleScopeName } from '../../utils/permissionLabels';
import type { MemberPermissionStatus, Permission, Role, SpaceMember, UserAccountLookupResult } from '../../types/api';

export function AdminRolesPage() {
  const [roles, setRoles] = useState<Role[]>([]);
  const [permissions, setPermissions] = useState<Permission[]>([]);
  const [userAccountId, setUserAccountId] = useState('');
  const [accountSearch, setAccountSearch] = useState('');
  const [accountSuggestions, setAccountSuggestions] = useState<UserAccountLookupResult[]>([]);
  const [showAccountSuggestions, setShowAccountSuggestions] = useState(false);
  const [selectedAccount, setSelectedAccount] = useState<UserAccountLookupResult | null>(null);
  const [accountMemberships, setAccountMemberships] = useState<SpaceMember[]>([]);
  const [selectedMembership, setSelectedMembership] = useState<SpaceMember | null>(null);
  const [memberPermissions, setMemberPermissions] = useState<MemberPermissionStatus[]>([]);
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

  async function handleSelectAccount(account: UserAccountLookupResult) {
    setSelectedAccount(account);
    setUserAccountId(String(account.userAccountId));
    setAccountSearch(`${account.fullName} (${getRoleName(account.accountType)})`);
    setAccountSuggestions([]);
    setShowAccountSuggestions(false);
    setSelectedMembership(null);
    setMemberPermissions([]);
    setError('');
    try {
      const memberships = await apiRequest<SpaceMember[]>(
        `/api/admin/roles/accounts/${account.userAccountId}/memberships`,
      );
      setAccountMemberships(memberships);
      if (memberships.length === 1) await handleSelectMembership(memberships[0]);
    } catch (err) {
      setAccountMemberships([]);
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل عضويات الحساب.');
    }
  }

  async function handleSelectMembership(member: SpaceMember) {
    setSelectedMembership(member);
    setError('');
    try {
      const data = await apiRequest<MemberPermissionStatus[]>(
        `/api/teacher-spaces/${member.teacherSpaceId}/members/${member.spaceMemberId}/permissions`,
      );
      setMemberPermissions(data);
    } catch (err) {
      setMemberPermissions([]);
      setError(err instanceof ApiError ? err.message : 'تعذر تحميل صلاحيات العضو.');
    }
  }

  async function handleToggleMemberPermission(permission: MemberPermissionStatus) {
    if (!selectedMembership) return;
    const enabled = !permission.isEnabled;
    setError('');
    try {
      await apiRequest(
        `/api/teacher-spaces/${selectedMembership.teacherSpaceId}/members/${selectedMembership.spaceMemberId}/permissions`,
        { method: 'POST', body: JSON.stringify({ permissionId: permission.permissionId, effect: enabled ? 'Allow' : 'Deny' }) },
      );
      setMemberPermissions((current) => current.map((item) =>
        item.permissionId === permission.permissionId ? { ...item, isEnabled: enabled } : item,
      ));
      setSuccess(`تم ${enabled ? 'تفعيل' : 'إيقاف'} صلاحية ${getPermissionName(permission.permissionKey)}.`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'تعذر تحديث الصلاحية.');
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
                setSelectedAccount(null);
                setAccountMemberships([]);
                setSelectedMembership(null);
                setMemberPermissions([]);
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
                    onClick={() => void handleSelectAccount(account)}
                    className="flex w-full items-center justify-between gap-3 px-3.5 py-2.5 text-right text-sm hover:bg-blue-50"
                  >
                    <span className="font-semibold">{account.fullName} <span className="text-xs font-normal text-slate-500">({getRoleName(account.accountType)})</span></span>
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
              <option key={role.roleId} value={role.roleId}>{getRoleName(role.name)} (#{role.roleId})</option>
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

      {selectedAccount && (
        <section className="rounded-2xl border border-slate-200 bg-white p-6 space-y-4">
          <div>
            <h2 className="text-lg font-extrabold text-slate-900">صلاحيات حساب {selectedAccount.fullName}</h2>
            <p className="mt-1 text-xs text-slate-500">
              رقم الحساب: {selectedAccount.userAccountId} · رقم الشخص: {selectedAccount.personId} · نوع الحساب: {getRoleName(selectedAccount.accountType)}
            </p>
          </div>

          {accountMemberships.length === 0 ? (
            <p className="rounded-xl bg-slate-50 p-4 text-sm text-slate-600">الحساب ليس عضوًا في أي مساحة مدرس، لذلك لا توجد صلاحيات مساحة لتعديلها.</p>
          ) : (
            <>
              {accountMemberships.length > 1 && (
                <div className="flex flex-wrap gap-2">
                  {accountMemberships.map((member) => (
                    <button
                      key={member.spaceMemberId}
                      type="button"
                      onClick={() => void handleSelectMembership(member)}
                      className={`rounded-xl border px-4 py-2 text-sm font-bold ${selectedMembership?.spaceMemberId === member.spaceMemberId ? 'border-blue-600 bg-blue-50 text-blue-700' : 'border-slate-200 text-slate-700 hover:bg-slate-50'}`}
                    >
                      {member.teacherSpaceName ?? `المساحة #${member.teacherSpaceId}`} · {member.status}
                    </button>
                  ))}
                </div>
              )}

              {selectedMembership && (
                <div className="space-y-3 border-t border-slate-100 pt-4">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <h3 className="font-extrabold text-slate-900">صلاحيات {selectedMembership.teacherSpaceName ?? `المساحة #${selectedMembership.teacherSpaceId}`}</h3>
                    {selectedMembership.status !== 'Active' && <span className="text-xs text-amber-700">العضوية منتهية؛ التعديل متوقف.</span>}
                  </div>
                  <div className="grid grid-cols-1 gap-2 md:grid-cols-2">
                    {memberPermissions.map((permission) => (
                      <div key={permission.permissionId} className="flex items-center justify-between gap-4 rounded-xl border border-slate-200 p-3">
                        <div>
                          <p className="text-sm font-bold text-slate-900">{getPermissionName(permission.permissionKey)}</p>
                          <p className="mt-0.5 text-xs leading-5 text-slate-500">{getPermissionDescription(permission.permissionKey, permission.description)}</p>
                        </div>
                        <button
                          type="button"
                          role="switch"
                          aria-checked={permission.isEnabled}
                          disabled={selectedMembership.status !== 'Active'}
                          onClick={() => void handleToggleMemberPermission(permission)}
                          className={`relative h-7 w-12 shrink-0 rounded-full transition-colors disabled:cursor-not-allowed disabled:opacity-50 ${permission.isEnabled ? 'bg-teal-600' : 'bg-slate-300'}`}
                          title={permission.isEnabled ? 'إيقاف الصلاحية' : 'تفعيل الصلاحية'}
                        >
                          <span className={`absolute top-1 h-5 w-5 rounded-full bg-white shadow transition-all ${permission.isEnabled ? 'right-1' : 'right-6'}`} />
                        </button>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </>
          )}
        </section>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="bg-white rounded-2xl border border-slate-200 p-6">
          <h3 className="text-base font-extrabold text-slate-900 mb-4">الأدوار</h3>
          <div className="space-y-2">
            {roles.map((r) => (
              <div
                key={r.roleId}
                className="rounded-xl border border-slate-200 p-3 flex items-center justify-between text-sm"
              >
                <div>
                  <span className="font-extrabold text-slate-900">{getRoleName(r.name)}</span>{' '}
                  <span className="text-xs text-slate-500">({getRoleScopeName(r.scope)} • #{r.roleId})</span>
                </div>
                <StatusBadge status={r.isActive ? 'Active' : 'Cancelled'} />
              </div>
            ))}
          </div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-6">
          <h3 className="text-base font-extrabold text-slate-900 mb-4">الصلاحيات المتاحة</h3>
          <div className="space-y-2 max-h-96 overflow-y-auto">
            {permissions.map((p) => (
              <div
                key={p.permissionId}
                className="rounded-xl border border-slate-200 p-3 text-sm"
              >
                <div className="font-bold text-slate-900">
                  {getPermissionName(p.permissionKey)}{' '}
                  <span className="text-xs font-normal text-slate-500">(#{p.permissionId})</span>
                </div>
                <p className="text-xs text-slate-500 mt-0.5">{getPermissionDescription(p.permissionKey, p.description)}</p>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
