import { act, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useNavigate, type NavigateFunction } from 'react-router-dom';
import { App } from '../App';
import { createMockBackend, type MockBackend } from '../mock/MockPanelApi';
import type { MockState } from '../mock/state';

/** «امروز» ثابت تست‌ها: ۱۴۰۵/۰۷/۲۰ — روز افتتاح حساب شرکت آلفا هم ۲۰ است (مجاز). */
export const TODAY = '2026-10-12';

export const USERS = {
  admin: 'admin', digital: 'digital', branch: 'branch', branch2: 'branch2', manager: 'manager', hr: 'hr.alfa', manager3: 'manager3',
} as const;

/** رفتن به آدرس دلخواه داخل نشست (مثل تایپ آدرس در مرورگر). */
let goTo: NavigateFunction | null = null;
function NavGrab() { goTo = useNavigate(); return null; }
export function visit(path: string) { return act(async () => { goTo!(path); }); }

export interface Session { backend: MockBackend; user: ReturnType<typeof userEvent.setup> }

/** پنل را با بک‌اند شبیه‌سازی‌شده بالا می‌آورد و از راه فرم ورود وارد می‌شود.
 * fullAdmin: false = مثل HttpPanelApi (Identity بدون endpointهای کامل مدیریت کاربر). */
export async function openPanelAs(userName: string, opts: { state?: MockState; path?: string; fullAdmin?: boolean } = {}): Promise<Session> {
  const backend = createMockBackend({ today: TODAY, state: opts.state });
  const user = userEvent.setup();
  const api = opts.fullAdmin === false ? { ...backend.api, users: { ...backend.api.users, fullAdmin: false } } : backend.api;
  render(<MemoryRouter initialEntries={[opts.path ?? '/']}><NavGrab /><App api={api} /></MemoryRouter>);
  await login(backend, user, userName);
  return { backend, user };
}

export async function login(backend: MockBackend, user: Session['user'], userName: string) {
  await screen.findByRole('form', { name: 'ورود به پنل' });
  await waitFor(() => expect(backend.lastCaptcha()).not.toBeNull());
  await user.type(screen.getByLabelText('نام کاربری'), userName);
  await user.type(screen.getByLabelText('رمز عبور'), userName);
  await user.type(screen.getByLabelText('کد امنیتی'), backend.lastCaptcha()!);
  await user.click(screen.getByRole('button', { name: 'ورود' }));
  await screen.findByRole('navigation', { name: 'بخش‌های پنل' });
}

/** نام تب‌های قابل‌مشاهده (بدون عدد روی تب). */
export function visibleTabs(): string[] {
  const nav = screen.getByRole('navigation', { name: 'بخش‌های پنل' });
  return within(nav).getAllByRole('link').map((a) => a.textContent!.replace(/[۰-۹]+$/, ''));
}

export async function openTab(user: Session['user'], name: string) {
  const nav = screen.getByRole('navigation', { name: 'بخش‌های پنل' });
  await user.click(within(nav).getByRole('link', { name: new RegExp(`^${name}`) }));
}

/** ردیف جدولی که این متن را دارد. */
export function row(table: string, text: string | RegExp): HTMLElement {
  const t = screen.getByRole('table', { name: table });
  const rows = within(t).getAllByRole('row').filter((r) => (typeof text === 'string' ? r.textContent?.includes(text) : text.test(r.textContent ?? '')));
  if (!rows.length) throw new Error(`ردیفی با «${text}» در جدول «${table}» نیست`);
  return rows[0];
}

export const tableText = (name: string) => screen.getByRole('table', { name }).textContent ?? '';

/** گرفتن api با نشست مستقل روی همان state (مثلاً ادمین در «مرورگر دیگر»). */
export async function apiAs(state: MockState, userName: string) {
  const b = createMockBackend({ today: TODAY, state });
  const c = await b.api.auth.captcha();
  await b.api.auth.login({ username: userName, password: userName, captchaToken: c.token, captchaValue: b.lastCaptcha()! });
  return b.api;
}

export function file(name: string, content = 'x'.repeat(2048), type = 'application/pdf') {
  return new File([content], name, { type });
}
