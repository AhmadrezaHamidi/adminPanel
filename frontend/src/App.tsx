import { useEffect, useMemo, useRef } from 'react';
import { Navigate, Route, Routes, useLocation, useNavigate } from 'react-router-dom';
import { ApiProvider } from './api/ApiContext';
import type { PanelApi } from './api/PanelApi';
import { AuthProvider, useAuth } from './auth/AuthContext';
import { withAuthGuard } from './auth/guard';
import { Layout } from './components/Layout';
import { Loading } from './components/ui';
import { panelRoutes } from './pages/routes';
import { LoginPage } from './pages/LoginPage';

/** api: HttpPanelApi (سرویس واقعی) یا MockPanelApi (شبیه‌سازی). */
export function App({ api }: { api: PanelApi }) {
  const expireRef = useRef<(() => void) | null>(null);
  const guarded = useMemo(() => withAuthGuard(api, () => expireRef.current?.()), [api]);
  return (
    <ApiProvider api={guarded}>
      <AuthProvider api={guarded} onExpireRef={expireRef}>
        <Shell />
      </AuthProvider>
    </ApiProvider>
  );
}

function Shell() {
  const { me, menu, loading } = useAuth();
  const { pathname } = useLocation();
  const navigate = useNavigate();
  const sawLogin = useRef(false);
  useEffect(() => { if (!me && !loading) sawLogin.current = true; }, [me, loading]);
  // ورود از صفحهٔ ورود: اگر آدرس فعلی (مثلاً آدرس نشست قبلی) در منوی این کاربر نیست، به اولین تب خودش برود.
  // «دسترسی ندارید» فقط برای دستکاری آدرس داخل نشست می‌ماند.
  useEffect(() => {
    if (!me || !sawLogin.current) return;
    sawLogin.current = false;
    if (!menu.some((m) => m.url === pathname)) navigate('/', { replace: true });
  }, [me]); // eslint-disable-line react-hooks/exhaustive-deps
  if (loading && !me) return <div className="center"><Loading /></div>;
  if (!me) return <LoginPage />;
  const first = menu[0]?.url ?? '/no-access';
  return (
    <Routes>
      <Route element={<Layout />}>
        {panelRoutes(menu)}
        <Route index element={<Navigate to={first} replace />} />
        <Route path="*" element={<Forbidden />} />
      </Route>
    </Routes>
  );
}

/** مسیری که در منوی کاربر نیست (حتی با دستکاری URL) — معیار پذیرش ۱ و ۴. */
function Forbidden() {
  return <section className="card" role="alert"><h2>دسترسی ندارید</h2><p>این بخش برای نقش شما فعال نیست.</p></section>;
}
