import { useEffect, useState } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { useApi } from '../api/ApiContext';
import type { PendingCounts } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { faDigits } from '../lib/format';

const SCOPE = ['سراسری', 'شعبه', 'شرکت'];

/** سرتیتر و تب‌ها: فقط تب‌های منوی کاربر (بخش بدون دسترسی کاملاً مخفی). */
export function Layout() {
  const { me, menu, logout } = useAuth();
  const api = useApi();
  const [counts, setCounts] = useState<PendingCounts>({});
  useEffect(() => { api.approvals.pendingCounts().then(setCounts).catch(() => setCounts({})); }, [api, menu]);
  const badge = (url?: string | null) => {
    const n = url === '/manager-approval' ? counts.managerApproval : url === '/credit-approval' ? counts.creditApproval : null;
    return n ? <span className="badge" aria-label={`${n} در انتظار`}>{faDigits(n)}</span> : null;
  };
  return (
    <div className="shell">
      <header className="top">
        <div>
          <h1>سامانهٔ اعتباری نوید امید (سانا)</h1>
          <div className="muted">طرح نگین میثاق</div>
        </div>
        <div className="who">
          <div data-testid="current-user">{me?.fullName} — {me?.branchName} {me?.branchCode ? `کد ${faDigits(me.branchCode)}` : ''}</div>
          <div className="muted">{me?.roles.map((r) => `${r.persianTitle} (${SCOPE[r.scopeType]}${r.scopeId ? ` ${faDigits(r.scopeId)}` : ''})`).join('، ')}</div>
          <button type="button" className="btn small light" onClick={() => void logout()}>خروج از حساب</button>
        </div>
      </header>
      <nav className="tabs" aria-label="بخش‌های پنل">
        {menu.map((m) => (
          <NavLink key={m.id} to={m.url ?? '/'} className={({ isActive }) => `tab-btn${isActive ? ' active' : ''}`}>
            {m.title}{badge(m.url)}
          </NavLink>
        ))}
      </nav>
      <main className="content"><Outlet /></main>
      <footer className="muted foot">توسعه‌دهندهٔ این سامانه شرکت امید پوم بانک سپه است.</footer>
    </div>
  );
}
