import { useCallback, useEffect, useState } from 'react';

export type Theme = 'light' | 'dark';

const systemTheme = (): Theme =>
  typeof window !== 'undefined' && window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';

function stored(): Theme | null {
  try {
    const t = localStorage.getItem('theme');
    return t === 'light' || t === 'dark' ? t : null;
  } catch { return null; }
}

/** تم روشن/تیره؛ پیش‌فرض از سیستم، انتخاب کاربر در localStorage می‌ماند (اگر در دسترس بود). */
export function useTheme() {
  const [theme, setThemeState] = useState<Theme>(() => stored() ?? systemTheme());
  useEffect(() => { document.documentElement.dataset.theme = theme; }, [theme]);
  const toggle = useCallback(() => {
    setThemeState((t) => {
      const next: Theme = t === 'dark' ? 'light' : 'dark';
      try { localStorage.setItem('theme', next); } catch { /* حالت خصوصی مرورگر */ }
      return next;
    });
  }, []);
  return { theme, toggle };
}
