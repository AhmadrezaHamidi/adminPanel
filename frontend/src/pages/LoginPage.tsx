import { useEffect, useState } from 'react';
import { useApi } from '../api/ApiContext';
import type { Captcha } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { Alert, Field } from '../components/ui';
import { IconBrand, IconCheckCircle, IconEye, IconEyeOff, IconRefresh } from '../components/icons';

/** کاربران نمونهٔ توسعه (رمز = نام کاربری). فقط وقتی سرور مقدار کپچا را بدهد (توسعه) نمایش داده می‌شوند. */
const DEV_USERS = [
  { username: 'admin', title: 'ادمین (مدیر سامانه)', scope: 'سراسری' },
  { username: 'digital', title: 'شعبهٔ دیجیتال', scope: 'سراسری، مشاهده + مدیریت کاربران' },
  { username: 'branch', title: 'کاربر شعبه', scope: 'شعبهٔ ۱۵۰۰۰۲' },
  { username: 'branch2', title: 'کاربر شعبه', scope: 'شعبهٔ ۱۵۰۰۰۳' },
  { username: 'manager', title: 'مدیر شرکت', scope: 'شرکت آلفا' },
  { username: 'manager3', title: 'مدیر شرکت', scope: 'شرکت گاما' },
  { username: 'hr.alfa', title: 'منابع انسانی شرکت', scope: 'شرکت آلفا' },
];

const HIGHLIGHTS = [
  'ورود یکپارچه؛ نقش و دامنهٔ دسترسی از Identity',
  'دسترسی هر کاربر: سراسری، شعبه یا شرکت',
  'هر تغییر دسترسی، نشست قبلی را باطل می‌کند',
];

/** R1 — ورود با نام کاربری، رمز و کپچا (جدول ورودی‌ها: نام کاربری ۴ تا ۳۰ حرف لاتین). */
export function LoginPage() {
  const api = useApi();
  const { refresh, notice } = useAuth();
  const [captcha, setCaptcha] = useState<Captcha | null>(null);
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [code, setCode] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const newCaptcha = () => api.auth.captcha().then(setCaptcha).catch(() => setCaptcha(null));
  useEffect(() => { void newCaptcha(); }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    if (!/^[a-zA-Z0-9_.-]{4,30}$/.test(username)) { setError('نام کاربری باید ۴ تا ۳۰ حرف و عدد لاتین باشد.'); return; }
    if (!password) { setError('رمز عبور را وارد کنید.'); return; }
    setBusy(true);
    try {
      await api.auth.login({ username, password, captchaToken: captcha?.token ?? '', captchaValue: code });
      await refresh();
    } catch (err) {
      setError((err as Error).message);
      setCode('');
      void newCaptcha(); // کپچا یک‌بارمصرف است
    } finally {
      setBusy(false);
    }
  };

  /** ورود سریع توسعه: کپچای تازه می‌گیرد و با مقدار آن (devValue) وارد می‌شود. */
  const quickLogin = async (u: string) => {
    setError(null);
    setBusy(true);
    try {
      const c = await api.auth.captcha();
      await api.auth.login({ username: u, password: u, captchaToken: c.token, captchaValue: c.devValue ?? '' });
      await refresh();
    } catch (err) {
      setError((err as Error).message);
      void newCaptcha();
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="login-screen">
      <aside className="login-brand" aria-hidden="true">
        <div className="login-brand-inner">
          <span className="brand-mark large"><IconBrand size={30} /></span>
          <h2>سامانهٔ اعتباری نوید امید</h2>
          <p>پنل مدیریت طرح نگین میثاق (سانا)</p>
          <ul>
            {HIGHLIGHTS.map((h) => <li key={h}><IconCheckCircle size={18} />{h}</li>)}
          </ul>
        </div>
      </aside>

      <div className="login-side">
        <form className="login-box" onSubmit={submit} aria-label="ورود به پنل">
          <h2>ورود به پنل مدیریت</h2>
          <div className="muted">سامانهٔ اعتباری نوید امید — طرح نگین میثاق</div>
          <Alert kind="warning">{notice}</Alert>
          <Field label="نام کاربری">{(id) => <input id={id} dir="ltr" autoComplete="username" autoFocus value={username} onChange={(e) => setUsername(e.target.value)} />}</Field>
          <Field label="رمز عبور">
            {(id) => (
              <div className="password-row">
                <input id={id} type={showPassword ? 'text' : 'password'} dir="ltr" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} />
                <button type="button" className="icon-btn" aria-label={showPassword ? 'پنهان کردن گذرواژه' : 'نمایش گذرواژه'} aria-pressed={showPassword} onClick={() => setShowPassword((v) => !v)}>
                  {showPassword ? <IconEyeOff size={18} /> : <IconEye size={18} />}
                </button>
              </div>
            )}
          </Field>
          <Field label="کد امنیتی">
            {(id) => (
              <div className="captcha-row">
                <input id={id} dir="ltr" inputMode="numeric" autoComplete="off" value={code} onChange={(e) => setCode(e.target.value)} />
                {captcha && <img src={captcha.image} alt="تصویر کد امنیتی" />}
                <button type="button" className="btn ghost small" onClick={() => void newCaptcha()}><IconRefresh size={15} />کد جدید</button>
              </div>
            )}
          </Field>
          <Alert>{error}</Alert>
          <button type="submit" className="btn wide" disabled={busy}>ورود</button>
        </form>

        {captcha?.devValue && (
          <section className="dev-login" aria-label="ورود سریع (فقط توسعه)">
            <h3>ورود سریع <span className="dev-tag">فقط توسعه</span></h3>
            <div className="dev-login-grid">
              {DEV_USERS.map((u) => (
                <button key={u.username} type="button" className="dev-user" disabled={busy} onClick={() => void quickLogin(u.username)}>
                  <span className="avatar sm" aria-hidden="true">{u.title.charAt(0)}</span>
                  <span className="dev-user-text">
                    <strong>{u.title}</strong>
                    <span className="muted">{u.scope}</span>
                    <code dir="ltr">{u.username}</code>
                  </span>
                </button>
              ))}
            </div>
          </section>
        )}
      </div>
    </div>
  );
}
