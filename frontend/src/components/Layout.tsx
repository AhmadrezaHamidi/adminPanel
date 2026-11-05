import { useEffect, useState } from 'react';
import { NavLink, Outlet, useLocation } from 'react-router-dom';
import { useApi } from '../api/ApiContext';
import type { PendingCounts } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { faDigits } from '../lib/format';
import { useTheme } from '../lib/theme';
import { IconBrand, IconClose, IconLogOut, IconMenu, IconMoon, IconSun, MENU_ICONS } from './icons';
import { Alert, Field, Modal, useSubmit } from './ui';

const SCOPE = ['سراسری', 'شعبه', 'شرکت'];

/** سایدبار راست (فقط تب‌های منوی کاربر)، نوار بالا با عنوان صفحه، تم و خروج. زیر ۹۰۰px سایدبار کشویی است. */
export function Layout() {
  const { me, menu, logout } = useAuth();
  const api = useApi();
  const { pathname } = useLocation();
  const { theme, toggle } = useTheme();
  const [counts, setCounts] = useState<PendingCounts>({});
  const [open, setOpen] = useState(false);
  const [changingPassword, setChangingPassword] = useState(false);

  useEffect(() => { api.approvals.pendingCounts().then(setCounts).catch(() => setCounts({})); }, [api, menu]);
  useEffect(() => { setOpen(false); }, [pathname]);
  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') setOpen(false); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open]);

  const badge = (url?: string | null) => {
    const sum = (...v: (number | null | undefined)[]) => v.reduce<number>((s, x) => s + (x ?? 0), 0) || null;
    const n = url === '/manager-approval' ? counts.managerApproval
      : url === '/credit-approval' ? sum(counts.creditApproval, counts.digitalApproval)
        : url === '/personnel' ? counts.personnelApproval : null;
    return n ? <span className="badge" aria-label={`${n} در انتظار`}>{faDigits(n)}</span> : null;
  };
  const current = menu.find((m) => m.url === pathname);
  const initial = (me?.fullName ?? '؟').trim().charAt(0);

  return (
    <div className="app">
      <a className="skip-link" href="#main">رفتن به محتوا</a>
      <aside className={`sidebar${open ? ' open' : ''}`} aria-label="ناوبری اصلی">
        <div className="brand">
          <span className="brand-mark"><IconBrand size={22} /></span>
          <div>
            <div className="brand-title">سامانهٔ اعتباری نوید امید</div>
            <div className="brand-sub">طرح نگین میثاق (سانا)</div>
          </div>
          <button type="button" className="icon-btn sidebar-close" aria-label="بستن منو" onClick={() => setOpen(false)}><IconClose size={18} /></button>
        </div>
        <nav className="nav" aria-label="بخش‌های پنل">
          {menu.map((m) => {
            const Icon = m.url ? MENU_ICONS[m.url] : undefined;
            return (
              <NavLink key={m.id} to={m.url ?? '/'} className={({ isActive }) => `nav-item tab-btn${isActive ? ' active' : ''}`}>
                {Icon ? <Icon size={19} className="nav-icon" /> : <span className="nav-icon" />}
                <span className="nav-label">{m.title}</span>
                {badge(m.url)}
              </NavLink>
            );
          })}
        </nav>
        <div className="side-foot">توسعه‌دهنده: شرکت امید پوم بانک سپه</div>
      </aside>
      {open && <div className="scrim" onClick={() => setOpen(false)} aria-hidden="true" />}

      <div className="main">
        <header className="topbar">
          <button type="button" className="icon-btn menu-btn" aria-label="باز کردن منو" aria-expanded={open} onClick={() => setOpen(true)}><IconMenu /></button>
          <h1 className="page-title">{current?.title ?? 'پنل مدیریت'}</h1>
          <div className="topbar-space" />
          <button type="button" className="icon-btn" onClick={toggle} aria-label={theme === 'dark' ? 'تم روشن' : 'تم تیره'} title={theme === 'dark' ? 'تم روشن' : 'تم تیره'}>
            {theme === 'dark' ? <IconSun /> : <IconMoon />}
          </button>
          <div className="user-chip" data-testid="current-user">
            <span className="avatar" aria-hidden="true">{initial}</span>
            <span className="user-text">
              <span className="user-name">{me?.fullName} — {me?.branchName} {me?.branchCode ? `کد ${faDigits(me.branchCode)}` : ''}</span>
              <span className="user-role">{me?.roles.map((r) => `${r.persianTitle} (${SCOPE[r.scopeType]}${r.scopeId ? ` ${faDigits(r.scopeId)}` : ''})`).join('، ')}</span>
            </span>
          </div>
          <button type="button" className="btn ghost small" onClick={() => setChangingPassword(true)}>تغییر رمز</button>
          <button type="button" className="btn ghost small logout" onClick={() => void logout()}><IconLogOut size={16} />خروج از حساب</button>
        </header>
        <main id="main" className="content" tabIndex={-1}><Outlet /></main>
      </div>
      {changingPassword && <ChangePassword onClose={() => setChangingPassword(false)} />}
    </div>
  );
}

/** تغییر رمز توسط خود کاربر؛ بقیهٔ نشست‌هایش بسته می‌شود، این نشست می‌ماند. */
function ChangePassword({ onClose }: { onClose: () => void }) {
  const api = useApi();
  const [f, setF] = useState({ currentPassword: '', newPassword: '', confirmNewPassword: '' });
  const s = useSubmit();
  return (
    <Modal title="تغییر رمز عبور" onClose={onClose}>
      <Field label="رمز فعلی">{(id) => <input id={id} type="password" dir="ltr" value={f.currentPassword} onChange={(e) => setF({ ...f, currentPassword: e.target.value })} />}</Field>
      <Field label="رمز جدید">{(id) => <input id={id} type="password" dir="ltr" value={f.newPassword} onChange={(e) => setF({ ...f, newPassword: e.target.value })} />}</Field>
      <Field label="تکرار رمز جدید">{(id) => <input id={id} type="password" dir="ltr" value={f.confirmNewPassword} onChange={(e) => setF({ ...f, confirmNewPassword: e.target.value })} />}</Field>
      <Alert>{s.error}</Alert>
      <Alert kind="success">{s.message}</Alert>
      <div className="actions">
        <button type="button" className="btn" disabled={s.busy} onClick={() => void s.submit(async () => {
          if (f.newPassword.length < 8) throw new Error('رمز جدید حداقل ۸ کاراکتر.');
          if (f.newPassword !== f.confirmNewPassword) throw new Error('تکرار رمز با رمز جدید یکی نیست.');
          await api.auth.changePassword(f);
          setF({ currentPassword: '', newPassword: '', confirmNewPassword: '' });
        }, 'رمز عبور تغییر کرد. نشست‌های دیگر شما بسته شد.')}>ثبت رمز جدید</button>
        <button type="button" className="btn ghost" onClick={onClose}>بستن</button>
      </div>
    </Modal>
  );
}
