import { useEffect, useMemo, useState } from 'react';
import { useApi } from '../api/ApiContext';
import type { AccessMatrix, CreatePanelUserInput, Effect, PanelUserDetails, PanelUserListItem, RoleLookup, ScopeType } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { Alert, Can, Field, Modal, Pager, useSubmit } from '../components/ui';
import { faDigits } from '../lib/format';
import { useLoad } from '../lib/useLoad';

/** تب «مدیریت کاربران» — US-A3 (ادمین)، US-C4 (شعبهٔ دیجیتال: فقط مشاهده). */
export function UsersPage() {
  const api = useApi();
  const [term, setTerm] = useState('');
  const [page, setPage] = useState(1);
  const users = useLoad(() => api.users.search({ term, page, pageSize: 100 }), [term, page]);
  const [editing, setEditing] = useState<PanelUserDetails | 'new' | null>(null);
  const [overrides, setOverrides] = useState<PanelUserDetails | null>(null);
  const [resetting, setResetting] = useState<PanelUserListItem | null>(null);
  const s = useSubmit();
  return (
    <>
      <section className="card">
        <div className="card-head">
          <h2>فهرست کاربران</h2>
          <Can perm="admin.users.write"><button type="button" className="btn" onClick={() => setEditing('new')}>افزودن کاربر</button></Can>
        </div>
        <input aria-label="جستجوی کاربر" placeholder="نام کاربری، نام، کد کاربر یا شعبه" value={term} onChange={(e) => { setPage(1); setTerm(e.target.value); }} />
        <Alert>{users.error ?? s.error}</Alert>
        <Alert kind="success">{s.message}</Alert>
        <div className="table-wrap">
          <table aria-label="کاربران">
            <thead><tr><th>نام کاربری</th><th>نام و نام خانوادگی</th><th>کد کاربر</th><th>شعبه</th><th>کد شعبه</th><th>نقش</th><th>وضعیت</th><th>عملیات</th></tr></thead>
            <tbody>
              {users.data?.items.map((u) => (
                <tr key={u.id}>
                  <td dir="ltr">{u.userName}</td><td>{u.fullName}</td><td>{faDigits(u.userCode ?? '')}</td><td>{u.branchName}</td><td>{faDigits(u.branchCode ?? '')}</td>
                  <td>{u.roles.map((r) => r.roleTitle).join('، ')}</td><td>{u.isActive ? 'فعال' : 'غیرفعال'}</td>
                  <td className="actions">
                    <Can perm="admin.users.write">
                      <button type="button" className="btn small ghost" onClick={async () => setEditing(await api.users.get(u.id))}>ویرایش {u.userName}</button>
                      <button type="button" className="btn small ghost" onClick={() => void s.submit(async () => { await api.users.setActive(u.id, !u.isActive); await users.reload(); })}>
                        {u.isActive ? `غیرفعال‌سازی ${u.userName}` : `فعال‌سازی ${u.userName}`}
                      </button>
                    </Can>
                    <Can perm="admin.users.assign">
                      <button type="button" className="btn small ghost" onClick={async () => setOverrides(await api.users.get(u.id))}>دسترسی‌های {u.userName}</button>
                    </Can>
                    <Can perm="admin.users.reset-password">
                      <button type="button" className="btn small ghost" onClick={() => setResetting(u)}>بازنشانی رمز {u.userName}</button>
                    </Can>
                    <Can perm="admin.users.revoke-sessions">
                      <button type="button" className="btn small ghost" onClick={() => {
                        if (!window.confirm(`همهٔ نشست‌های ${u.userName} بسته شود؟ کاربر باید دوباره وارد شود.`)) return;
                        void s.submit(async () => { await api.users.revokeSessions(u.id); }, `نشست‌های ${u.userName} بسته شد.`);
                      }}>خروج اجباری {u.userName}</button>
                    </Can>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {users.data && <Pager page={page} pageSize={users.data.pageSize} total={users.data.totalCount} onChange={setPage} />}
      </section>
      {resetting && <ResetPassword user={resetting} onClose={() => setResetting(null)} />}
      {editing && <UserForm user={editing === 'new' ? null : editing} onClose={() => setEditing(null)} onSaved={async () => { setEditing(null); await users.reload(); }} />}
      {overrides && <UserOverrides user={overrides} onClose={() => setOverrides(null)} />}
      <RoleMatrix />
    </>
  );
}

function UserForm({ user, onClose, onSaved }: { user: PanelUserDetails | null; onClose: () => void; onSaved: () => Promise<void> }) {
  const api = useApi();
  const [roles, setRoles] = useState<RoleLookup[]>([]);
  const [companies, setCompanies] = useState<{ id: string; title: string }[]>([]);
  const [f, setF] = useState({ userName: user?.userName ?? '', password: '', fullName: user?.fullName ?? '', userCode: user?.userCode ?? '', branchName: user?.branchName ?? '', branchCode: user?.branchCode ?? '' });
  const [roleId, setRoleId] = useState<number | null>(user?.roles[0]?.roleId ?? null);
  const [companyId, setCompanyId] = useState<string>(user?.roles[0]?.scopeType === 2 ? user.roles[0].scopeId ?? '' : '');
  const s = useSubmit();
  useEffect(() => {
    api.users.roleLookup().then(setRoles).catch(() => setRoles([]));
    api.companies.lookup().then(setCompanies).catch(() => setCompanies([]));
  }, [api]);
  const role = roles.find((r) => r.id === roleId);
  const set = (p: Partial<typeof f>) => setF({ ...f, ...p });
  const save = async () => {
    if (!role) throw new Error('نقش را انتخاب کنید.');
    const scope = role.allowedScopeType === 0 ? { scopeType: 0 as const, scopeId: null } : role.allowedScopeType === 1 ? { scopeType: 1 as const, scopeId: f.branchCode } : { scopeType: 2 as const, scopeId: companyId };
    if (scope.scopeType === 2 && !companyId) throw new Error('برای نقش شرکت، شرکت را انتخاب کنید.');
    if (user) {
      const updated = await api.users.update(user.id, { fullName: f.fullName, userCode: f.userCode, branchCode: f.branchCode, branchName: f.branchName, rowVersion: user.rowVersion });
      const current = user.roles[0];
      const same = user.roles.length === 1 && current.roleId === role.id && current.scopeType === scope.scopeType && (current.scopeId ?? null) === (scope.scopeId ?? null);
      if (!same) await api.users.updateAssignments(user.id, [{ roleId: role.id, scope }], updated.rowVersion); // تغییر نقش ← کاربر خارج می‌شود
    } else {
      const input: CreatePanelUserInput = { ...f, assignments: [{ roleId: role.id, scope }] };
      await api.users.create(input);
    }
    await onSaved();
  };
  return (
    <Modal title={user ? `ویرایش کاربر ${user.userName}` : 'افزودن کاربر'} onClose={onClose}>
      <p className="muted">برای هر شعبه یک کاربر با نام کاربری و رمز عبور مجزا تعریف کنید. نام و کد شعبه هنگام ثبت شرکت به‌عنوان «ثبت‌کننده» ذخیره می‌شود.</p>
      <div className="grid2">
        <Field label="نام کاربری">{(id) => <input id={id} dir="ltr" disabled={!!user} value={f.userName} onChange={(e) => set({ userName: e.target.value })} />}</Field>
        {!user && <Field label="رمز عبور">{(id) => <input id={id} type="password" dir="ltr" value={f.password} onChange={(e) => set({ password: e.target.value })} />}</Field>}
        <Field label="نام و نام خانوادگی کاربر">{(id) => <input id={id} value={f.fullName} onChange={(e) => set({ fullName: e.target.value })} />}</Field>
        <Field label="کد کاربر">{(id) => <input id={id} dir="ltr" value={f.userCode} onChange={(e) => set({ userCode: e.target.value })} />}</Field>
        <Field label="نام شعبه">{(id) => <input id={id} value={f.branchName} onChange={(e) => set({ branchName: e.target.value })} />}</Field>
        <Field label="کد شعبه">{(id) => <input id={id} dir="ltr" value={f.branchCode} onChange={(e) => set({ branchCode: e.target.value })} />}</Field>
        <Field label="نقش">
          {(id) => <select id={id} value={roleId ?? ''} onChange={(e) => setRoleId(e.target.value ? Number(e.target.value) : null)}>
            <option value="">— انتخاب نقش —</option>{roles.map((r) => <option key={r.id} value={r.id}>{r.persianTitle}</option>)}
          </select>}
        </Field>
        {role?.allowedScopeType === 2 && (
          <Field label="شرکت">{(id) => <select id={id} value={companyId} onChange={(e) => setCompanyId(e.target.value)}><option value="">— انتخاب شرکت —</option>{companies.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}</select>}</Field>
        )}
      </div>
      {role?.allowedScopeType === 1 && <p className="muted">دامنهٔ دسترسی: شعبهٔ {faDigits(f.branchCode)} (فقط شرکت‌های همین شعبه).</p>}
      <Alert>{s.error}</Alert>
      <div className="actions"><button type="button" className="btn" disabled={s.busy} onClick={() => void s.submit(save)}>ثبت کاربر</button><button type="button" className="btn ghost" onClick={onClose}>انصراف</button></div>
    </Modal>
  );
}

type OverrideRow = { effect: 0 | Effect; scopeType: ScopeType; scopeId: string };
const SCOPE_TITLE = ['سراسری', 'شعبه', 'شرکت'];

/**
 * دسترسی به‌ازای هر کاربر (نکات تکمیلی سند): طبق نقش / اعطا / سلب، هر کدام با دامنه (US-A3):
 * سراسری، یک شعبه (کد شعبه) یا یک شرکت.
 */
function UserOverrides({ user, onClose }: { user: PanelUserDetails; onClose: () => void }) {
  const api = useApi();
  const matrix = useLoad(() => api.users.accessMatrix(), []);
  const companies = useLoad(() => api.companies.lookup().catch(() => []), []);
  const [state, setState] = useState<Record<number, OverrideRow>>(() =>
    Object.fromEntries(user.overrides.map((o) => [o.permissionId, { effect: o.effect, scopeType: o.scopeType, scopeId: o.scopeId ?? '' }])));
  const s = useSubmit();
  const row = (pid: number): OverrideRow => state[pid] ?? { effect: 0, scopeType: 0, scopeId: '' };
  const set = (pid: number, patch: Partial<OverrideRow>) => setState({ ...state, [pid]: { ...row(pid), ...patch } });
  return (
    <Modal title={`دسترسی‌های اختصاصی ${user.fullName}`} onClose={onClose}>
      <p className="muted">«اعطا» و «سلب» روی دسترسی نقش کاربر اعمال می‌شود و دامنه دارد؛ «سلب» در همان دامنه بر «اعطا» مقدم است. بعد از ذخیره، کاربر از سامانه خارج می‌شود.</p>
      <div className="overrides">
        {matrix.data?.permissions.map((p) => {
          const r = row(p.id);
          return (
            <div key={p.id} className="override-row">
              <span>{p.title}</span>
              <select aria-label={`دسترسی ${p.title}`} value={r.effect} onChange={(e) => set(p.id, { effect: Number(e.target.value) as 0 | Effect })}>
                <option value={0}>طبق نقش</option><option value={1}>اعطا</option><option value={2}>سلب</option>
              </select>
              {r.effect !== 0 && (
                <>
                  <select aria-label={`دامنهٔ ${p.title}`} value={r.scopeType} onChange={(e) => set(p.id, { scopeType: Number(e.target.value) as ScopeType, scopeId: '' })}>
                    {SCOPE_TITLE.map((t, i) => <option key={t} value={i}>{t}</option>)}
                  </select>
                  {r.scopeType === 1 && <input aria-label={`کد شعبهٔ ${p.title}`} dir="ltr" value={r.scopeId} onChange={(e) => set(p.id, { scopeId: e.target.value })} />}
                  {r.scopeType === 2 && (
                    <select aria-label={`شرکتِ ${p.title}`} value={r.scopeId} onChange={(e) => set(p.id, { scopeId: e.target.value })}>
                      <option value="">— انتخاب شرکت —</option>{companies.data?.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
                    </select>
                  )}
                </>
              )}
            </div>
          );
        })}
      </div>
      <Alert>{s.error}</Alert>
      <Alert kind="success">{s.message}</Alert>
      <button type="button" className="btn" onClick={() => void s.submit(async () => {
        const list = Object.entries(state).filter(([, v]) => v.effect).map(([id, v]) => {
          if (v.scopeType !== 0 && !v.scopeId.trim()) throw new Error('برای دامنهٔ شعبه یا شرکت، شناسهٔ دامنه را وارد کنید.');
          return { permissionId: Number(id), effect: v.effect as Effect, scope: { scopeType: v.scopeType, scopeId: v.scopeType === 0 ? null : v.scopeId.trim() } };
        });
        await api.users.updateOverrides(user.id, list, user.rowVersion);
      }, 'دسترسی‌های کاربر ذخیره شد.')}>ذخیرهٔ دسترسی‌های کاربر</button>
    </Modal>
  );
}

/** بازنشانی رمز توسط ادمین؛ همهٔ نشست‌های کاربر بسته می‌شود. */
function ResetPassword({ user, onClose }: { user: PanelUserListItem; onClose: () => void }) {
  const api = useApi();
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const s = useSubmit();
  return (
    <Modal title={`بازنشانی رمز ${user.userName}`} onClose={onClose}>
      <Field label="رمز جدید">{(id) => <input id={id} type="password" dir="ltr" value={password} onChange={(e) => setPassword(e.target.value)} />}</Field>
      <Field label="تکرار رمز جدید">{(id) => <input id={id} type="password" dir="ltr" value={confirm} onChange={(e) => setConfirm(e.target.value)} />}</Field>
      <Alert>{s.error}</Alert>
      <Alert kind="success">{s.message}</Alert>
      <div className="actions">
        <button type="button" className="btn" disabled={s.busy} onClick={() => void s.submit(async () => {
          if (password.length < 8) throw new Error('رمز عبور حداقل ۸ کاراکتر.');
          if (password !== confirm) throw new Error('تکرار رمز با رمز جدید یکی نیست.');
          await api.users.resetPassword(user.id, password);
          setPassword(''); setConfirm('');
        }, 'رمز بازنشانی شد و نشست‌های کاربر بسته شد.')}>ثبت رمز جدید</button>
        <button type="button" className="btn ghost" onClick={onClose}>بستن</button>
      </div>
    </Modal>
  );
}

/** «مدیریت دسترسی نقش‌ها به تب‌ها»: یک جدول برای همهٔ نقش‌ها و یک دکمهٔ ذخیره. */
function RoleMatrix() {
  const api = useApi();
  const { can } = useAuth();
  const { data, error, reload } = useLoad<AccessMatrix>(() => api.users.accessMatrix(), []);
  const [checked, setChecked] = useState<Record<number, Set<number>>>({});
  const [creating, setCreating] = useState(false);
  const s = useSubmit();
  const editable = can('admin.roles.write');
  useEffect(() => { if (data) setChecked(Object.fromEntries(data.roles.map((r) => [r.roleId, new Set(r.permissionIds)]))); }, [data]);
  const groups = useMemo(() => {
    const map = new Map<string, AccessMatrix['permissions']>();
    data?.permissions.forEach((p) => { const g = p.title.split(' — ')[0]; map.set(g, [...(map.get(g) ?? []), p]); });
    return [...map.entries()];
  }, [data]);
  if (error) return <Alert>{error}</Alert>;
  if (!data) return null;
  const toggle = (roleId: number, pid: number) => {
    const next = new Set(checked[roleId]);
    if (next.has(pid)) next.delete(pid); else next.add(pid);
    setChecked({ ...checked, [roleId]: next });
  };
  const changed = data.roles.filter((r) => {
    const now = checked[r.roleId];
    return now && (now.size !== r.permissionIds.length || r.permissionIds.some((x) => !now.has(x)));
  });
  return (
    <section className="card">
      <div className="card-head">
        <h2>مدیریت دسترسی نقش‌ها به تب‌ها</h2>
        {editable && <button type="button" className="btn" onClick={() => setCreating(true)}>+ تعریف نقش جدید</button>}
      </div>
      <p className="muted">با تیک‌زدن/برداشتن هر خانه، دسترسی همهٔ کاربران آن نقش تعیین می‌شود.{!editable && ' (فقط مشاهده)'}</p>
      <div className="table-wrap matrix">
        <table aria-label="ماتریس دسترسی نقش‌ها">
          <thead>
            <tr><th rowSpan={2}>نقش</th>{groups.map(([g, ps]) => <th key={g} colSpan={ps.length}>{g}</th>)}</tr>
            <tr>{groups.flatMap(([, ps]) => ps.map((p) => <th key={p.id} className="small">{p.title.split(' — ')[1]}</th>))}</tr>
          </thead>
          <tbody>
            {data.roles.map((r) => (
              <tr key={r.roleId}>
                <th>{r.persianTitle}</th>
                {groups.flatMap(([, ps]) => ps.map((p) => (
                  <td key={p.id}><input type="checkbox" aria-label={`${r.persianTitle} — ${p.title}`} disabled={!editable} checked={checked[r.roleId]?.has(p.id) ?? false} onChange={() => toggle(r.roleId, p.id)} /></td>
                )))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Alert>{s.error}</Alert>
      <Alert kind="success">{s.message}</Alert>
      {editable && (
        <button type="button" className="btn" disabled={s.busy || !changed.length} onClick={() => void s.submit(async () => {
          await api.users.saveAccessMatrix(changed.map((r) => ({ roleId: r.roleId, permissionIds: [...checked[r.roleId]], rowVersion: r.rowVersion })));
          await reload();
        }, 'دسترسی نقش‌ها ذخیره شد. کاربران این نقش‌ها باید دوباره وارد شوند.')}>ذخیره دسترسی نقش‌ها</button>
      )}
      {creating && <CreateRole onClose={() => setCreating(false)} onCreated={async () => { setCreating(false); await reload(); }} />}
    </section>
  );
}

/** US-A3: تعریف نقش جدید با دامنهٔ مجاز؛ دسترسی‌هایش بعد از ساخت در همین ماتریس تیک می‌خورد. */
function CreateRole({ onClose, onCreated }: { onClose: () => void; onCreated: () => Promise<void> }) {
  const api = useApi();
  const [title, setTitle] = useState('');
  const [persianTitle, setPersianTitle] = useState('');
  const [scope, setScope] = useState<ScopeType>(1);
  const s = useSubmit();
  return (
    <Modal title="تعریف نقش جدید" onClose={onClose}>
      <Field label="نام فارسی نقش">{(id) => <input id={id} value={persianTitle} onChange={(e) => setPersianTitle(e.target.value)} />}</Field>
      <Field label="نام لاتین (کلید یکتا)" hint="فقط حروف و اعداد لاتین، _ . -">{(id) => <input id={id} dir="ltr" value={title} onChange={(e) => setTitle(e.target.value)} />}</Field>
      <Field label="دامنهٔ انتساب">
        {(id) => <select id={id} value={scope} onChange={(e) => setScope(Number(e.target.value) as ScopeType)}>
          <option value={0}>سراسری (همهٔ شعب و شرکت‌ها)</option><option value={1}>شعبه</option><option value={2}>شرکت</option>
        </select>}
      </Field>
      <Alert>{s.error}</Alert>
      <div className="actions">
        <button type="button" className="btn" disabled={s.busy} onClick={() => void s.submit(async () => {
          await api.users.createRole({ title: title.trim(), persianTitle: persianTitle.trim(), allowedScopeType: scope, permissionIds: [] });
          await onCreated();
        })}>ثبت نقش</button>
        <button type="button" className="btn ghost" onClick={onClose}>انصراف</button>
      </div>
    </Modal>
  );
}
