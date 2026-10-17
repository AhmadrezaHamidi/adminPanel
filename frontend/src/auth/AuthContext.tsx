import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import type { PanelApi } from '../api/PanelApi';
import type { Me, MenuItem } from '../api/types';
import { can as canGrant, hasAnywhere, type Grant, type Resource } from './permissions';

interface AuthValue {
  me: Me | null;
  menu: MenuItem[];
  loading: boolean;
  /** پیام خروج اجباری (مثلاً بعد از تغییر دسترسی) */
  notice: string | null;
  refresh(): Promise<void>;
  logout(): Promise<void>;
  /** دکمه‌ها: آیا کاربر این کلید را روی این منبع (یا در هر دامنه‌ای اگر منبع نیامده) دارد؟ */
  can(key: string, resource?: Resource): boolean;
  /** ادمین سامانه: ویرایش «اطلاعات پایهٔ طرح» با دامنهٔ سراسری (طبق ماتریس سند فقط ادمین). */
  isSystemAdmin: boolean;
  expire(message?: string): void;
}

const AuthContext = createContext<AuthValue | null>(null);

export function AuthProvider({ api, children, onExpireRef }: { api: PanelApi; children: ReactNode; onExpireRef?: { current: (() => void) | null } }) {
  const [me, setMe] = useState<Me | null>(null);
  const [menu, setMenu] = useState<MenuItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [notice, setNotice] = useState<string | null>(null);
  const loggedIn = useRef(false);
  useEffect(() => { loggedIn.current = !!me; }, [me]);

  const refresh = useCallback(async () => {
    setLoading(true);
    try {
      const [m, items] = await Promise.all([api.auth.me(), api.auth.menu()]);
      setMe(m);
      setMenu(items);
    } catch {
      setMe(null);
      setMenu([]);
    } finally {
      setLoading(false);
    }
  }, [api]);

  /** 401 وسط کار ← خروج با پیام؛ 401 قبل از ورود (بارگذاری اولیه) پیام ندارد. */
  const expire = useCallback((message = 'نشست شما پایان یافت یا دسترسی‌تان تغییر کرد؛ لطفاً دوباره وارد شوید.') => {
    if (loggedIn.current) setNotice(message);
    setMe(null);
    setMenu([]);
  }, []);

  useEffect(() => { if (onExpireRef) onExpireRef.current = () => expire(); }, [expire, onExpireRef]);
  useEffect(() => { void refresh(); }, [refresh]);

  const grants: Grant[] = useMemo(
    () => (me?.permissions ?? []).flatMap((p) => p.scopes.map((s) => ({ key: p.key, effect: 1 as const, scopeType: s.scopeType, scopeId: s.scopeId }))),
    [me],
  );

  const value: AuthValue = {
    me, menu, loading, notice, refresh, expire,
    logout: async () => { try { await api.auth.logout(); } finally { setMe(null); setMenu([]); setNotice(null); } },
    can: (key, resource) => (resource ? canGrant(grants, key, resource) : hasAnywhere(grants, key)),
    isSystemAdmin: canGrant(grants, 'facility.basic-info.edit'),
  };
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthValue {
  const v = useContext(AuthContext);
  if (!v) throw new Error('AuthProvider لازم است.');
  return v;
}
