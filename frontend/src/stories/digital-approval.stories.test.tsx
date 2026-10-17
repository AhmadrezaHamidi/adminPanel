import { screen, waitFor, within } from '@testing-library/react';
import { createSeed } from '../mock/state';
import { apiAs, openPanelAs, openTab, TODAY, USERS } from '../test/utils';

// Q14: مرحلهٔ اختیاری «تأیید شعبهٔ دیجیتال» پس از تأیید اعتبارات (سوییچ در اطلاعات پایه)

async function stateWithDigitalStageOn() {
  const state = createSeed(TODAY);
  const admin = await apiAs(state, USERS.admin);
  const info = await admin.basicInfo.get(1);
  await admin.basicInfo.update(1, { ...info, digitalApprovalEnabled: true });
  return state;
}

describe('مرحلهٔ تأیید شعبهٔ دیجیتال (Q14)', () => {
  it('ادمین سوییچ مرحله را در اطلاعات پایه روشن و ذخیره می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.admin);
    await openTab(user, 'اطلاعات پایه طرح');
    const toggle = await screen.findByRole('checkbox', { name: /مرحلهٔ تأیید شعبهٔ دیجیتال/ });
    expect(toggle).not.toBeChecked();
    await user.click(toggle);
    await user.click(screen.getByRole('button', { name: 'ذخیره تنظیمات پایه' }));
    expect(await screen.findByText('تنظیمات پایه ذخیره شد.')).toBeInTheDocument();
    expect(backend.state.basicInfo.digitalApprovalEnabled).toBe(true);
  });

  it('با روشن بودن مرحله، تأیید اعتبارات درخواست را به صف دیجیتال می‌برد و دیجیتال نهایی‌اش می‌کند', async () => {
    const state = await stateWithDigitalStageOn();
    const branch = await apiAs(state, USERS.branch);
    const zahra = (await branch.approvals.creditQueue({})).items.find((i) => i.personnelName === 'زهرا احمدی')!;
    expect((await branch.approvals.creditDecide({ requestIds: [zahra.id], decision: 1 })).processed).toBe(1);
    expect(state.loans.find((l) => l.id === zahra.id)!.status).toBe(5);   // در انتظار شعبهٔ دیجیتال، هنوز تأییدشده نیست

    const { user, backend } = await openPanelAs(USERS.digital, { state });
    await openTab(user, 'تأیید اعتبارات');
    const queue = await screen.findByRole('table', { name: 'صف تأیید شعبهٔ دیجیتال' });
    await user.click(await within(queue).findByRole('button', { name: 'تأیید زهرا احمدی' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'ثبت تأیید' }));
    await waitFor(() => expect(backend.state.loans.find((l) => l.id === zahra.id)!.status).toBe(7));
  });

  it('کاربر شعبه بخش دیجیتال را نمی‌بیند و تصمیم دیجیتال برایش ۴۰۳ است؛ رد بدون دلیل پذیرفته نمی‌شود', async () => {
    const state = await stateWithDigitalStageOn();
    const { user } = await openPanelAs(USERS.branch, { state });
    await openTab(user, 'تأیید اعتبارات');
    await screen.findByRole('table', { name: 'صف تأیید' });
    expect(screen.queryByRole('table', { name: 'صف تأیید شعبهٔ دیجیتال' })).not.toBeInTheDocument();

    const branch = await apiAs(state, USERS.branch);
    await expect(branch.approvals.digitalDecide({ requestIds: [1], decision: 1 })).rejects.toMatchObject({ status: 403 });
    const digital = await apiAs(state, USERS.digital);
    await expect(digital.approvals.digitalDecide({ requestIds: [1], decision: 2 })).rejects.toMatchObject({ status: 400 });
  });
});
