import { Route } from 'react-router-dom';
import type { MenuItem } from '../api/types';
import { CreditApprovalPage, DigitalApprovalPage, ManagerApprovalPage } from './ApprovalPages';
import { BasicInfoPage } from './BasicInfoPage';
import { ChangeLogPage } from './ChangeLogPage';
import { CompaniesPage } from './CompaniesPage';
import { DashboardPage } from './DashboardPage';
import { LoansPage } from './LoansPage';
import { PersonnelPage } from './PersonnelPage';
import { UsersPage } from './UsersPage';

const PAGES: Record<string, () => JSX.Element> = {
  '/basic-info': BasicInfoPage,
  '/companies': CompaniesPage,
  '/personnel': PersonnelPage,
  '/loans': LoansPage,
  '/manager-approval': ManagerApprovalPage,
  '/credit-approval': CreditApprovalPage,
  '/digital-approval': DigitalApprovalPage,
  '/dashboard': DashboardPage,
  '/users': UsersPage,
  '/change-log': ChangeLogPage,
  // آدرس منوها در دیتابیس Identity (اسکریپت ۰۵، @menuMap) — همان صفحه‌ها
  '/loan-allocation': LoansPage,
  '/user-management': UsersPage,
};

/** فقط مسیرهای منوی کاربر ثبت می‌شوند؛ بقیه به «دسترسی ندارید» می‌رسند. */
export function panelRoutes(menu: MenuItem[]) {
  return menu.filter((m) => m.url && PAGES[m.url]).map((m) => {
    const Page = PAGES[m.url!];
    return <Route key={m.url} path={m.url!.slice(1)} element={<Page />} />;
  });
}
