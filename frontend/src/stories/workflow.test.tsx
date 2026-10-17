import { createSeed } from '../mock/state';
import { apiAs, TODAY, USERS } from '../test/utils';

// قواعد فرایندی ۱ تا ۵: ثبت (منابع انسانی) ← مدیر شرکت ← کاربر شعبه ← مرحلهٔ پس از تأیید؛ همراه گزارش تغییرات

describe('جریان کامل وام', () => {
  it('منابع انسانی ← مدیر شرکت ← کاربر شعبه ← تأیید و ثبت در گزارش', async () => {
    const state = createSeed(TODAY);
    const hr = await apiAs(state, USERS.hr);
    const manager = await apiAs(state, USERS.manager);
    const branch = await apiAs(state, USERS.branch);
    const branch2 = await apiAs(state, USERS.branch2);
    const admin = await apiAs(state, USERS.admin);

    const before = (await hr.loans.credit(1)).plans[0].remainingThisMonth;
    const { requests: [req] } = await hr.loans.create(1, { planId: 1, baseDate: TODAY, mode: 1, amount: 25_000_000, items: [{ personnelId: 103 }] });
    expect((await hr.loans.credit(1)).plans[0].remainingThisMonth).toBe(before - 25_000_000);

    // قبل از تأیید مدیر، کاربر شعبه آن را در صف نمی‌بیند
    expect((await branch.approvals.creditQueue({})).items.some((r) => r.id === req.id)).toBe(false);
    expect((await manager.approvals.pendingCounts()).managerApproval).toBe(2);
    await manager.approvals.managerDecide({ requestIds: [req.id], decision: 1 });

    // کاربر شعبهٔ دیگر نمی‌تواند تصمیم بگیرد (در Skipped)
    const other = await branch2.approvals.creditDecide({ requestIds: [req.id], decision: 1 });
    expect(other.processed).toBe(0);
    expect(other.skipped[0].reason).toBe('خارج از دامنهٔ شما');

    const done = await branch.approvals.creditDecide({ requestIds: [req.id], decision: 1 });
    expect(done.processed).toBe(1);
    await branch.approvals.setPostStage(req.id, 1);

    const final = (await admin.loans.search({ companyId: 1 })).items.find((r) => r.id === req.id)!;
    expect(final.status).toBe(7);
    expect(final.postStage).toBe(1);
    const log = (await admin.changeLogs.search({ category: 3 })).items.map((l) => l.action);
    expect(log).toEqual(expect.arrayContaining(['ثبت درخواست وام', 'تأیید درخواست', 'تغییر مرحله پس از تأیید']));
  });

  it('مجموع بیش از اعتبار طرح و تاریخ مبنای خارج از یک ماه گذشته رد می‌شود (قواعد ۹ و ۱۰)', async () => {
    const state = createSeed(TODAY);
    const manager = await apiAs(state, USERS.manager);
    const remaining = (await manager.loans.credit(1)).plans[0].remainingThisMonth;
    await expect(manager.loans.create(1, { planId: 1, baseDate: TODAY, mode: 1, amount: remaining + 1, items: [{ personnelId: 103 }] }))
      .rejects.toThrow(/بیشتر از اعتبار/);
    await expect(manager.loans.create(1, { planId: 1, baseDate: '2026-08-01', mode: 1, amount: 20_000_000, items: [{ personnelId: 103 }] }))
      .rejects.toThrow(/یک ماه گذشته/);
  });
});
