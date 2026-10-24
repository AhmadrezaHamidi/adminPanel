import { screen, waitFor, within } from '@testing-library/react';
import { openPanelAs, openTab, tableText, USERS } from '../test/utils';

// «ساخت کاربر دوم از پنل خطا می‌دهد»: دو کاربر پشت‌سرهم از همان فرم، هر دو باید ثبت شوند.
// حالت واقعی (fullAdmin: false) همان دکمه‌ها و فرم را دارد که Identity برایشان endpoint دارد.
describe('تعریف کاربر از پنل', () => {
  it('ادمین دو کاربر شعبه را پشت‌سرهم تعریف می‌کند و هر دو در فهرست می‌آیند', async () => {
    const { user, backend } = await openPanelAs(USERS.admin, { fullAdmin: false });
    await openTab(user, 'مدیریت کاربران');
    await screen.findByRole('table', { name: 'کاربران' });

    for (const [name, code] of [['vanak.one', 'U801'], ['vanak.two', 'U802']] as const) {
      await user.click(screen.getByRole('button', { name: 'افزودن کاربر' }));
      const dialog = screen.getByRole('dialog');
      await user.type(within(dialog).getByLabelText('نام کاربری'), name);
      await user.type(within(dialog).getByLabelText('رمز عبور'), 'Aa@12345');
      await user.type(within(dialog).getByLabelText('نام و نام خانوادگی کاربر'), `کارشناس ${code}`);
      await user.type(within(dialog).getByLabelText('کد کاربر'), code);
      await user.type(within(dialog).getByLabelText('نام شعبه'), 'شعبه ونک');
      await user.type(within(dialog).getByLabelText('کد شعبه'), '150003');
      await waitFor(() => expect(within(dialog).getAllByRole('option').length).toBeGreaterThan(2));
      await user.selectOptions(within(dialog).getByLabelText('نقش'), 'کاربر شعبه');
      await user.click(within(dialog).getByRole('button', { name: 'ثبت کاربر' }));
      await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    }

    expect(tableText('کاربران')).toContain('vanak.one');
    expect(tableText('کاربران')).toContain('vanak.two');
    const created = backend.state.users.filter((u) => u.userName.startsWith('vanak.'));
    expect(created).toHaveLength(2);
    expect(created.map((u) => u.assignments)).toEqual([
      [{ roleId: 3, scopeType: 1, scopeId: '150003' }], [{ roleId: 3, scopeType: 1, scopeId: '150003' }],
    ]);
  });
});
