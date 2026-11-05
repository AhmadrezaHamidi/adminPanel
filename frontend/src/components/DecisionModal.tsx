import { useState } from 'react';
import { Decision, ReasonType } from '../api/types';
import { required as requiredMsg } from '../lib/validate';
import { Alert, Field, Modal, useReasons, useSubmit } from './ui';

/**
 * مدال تأیید/رد (تکی یا گروهی): رد ← دلیل از فهرست و توضیح الزامی؛ یکسان برای همه (قاعدهٔ ۷).
 * required (US-A6، تصمیم ادمین): توضیحات و پیوست فایل در تأیید و رد هر دو الزامی است.
 * optionalReject (رد پرسنل، سند «پرسنل شرکت ۲»): دلیل و توضیح رد هر دو اختیاری‌اند.
 */
export function DecisionModal({ decision, count, onCancel, onConfirm, withAttachment, required: isRequired = false, optionalReject = false, reasonType = ReasonType.LoanReject }: {
  decision: Decision; count: number; onCancel: () => void; withAttachment?: boolean; required?: boolean; optionalReject?: boolean; reasonType?: ReasonType;
  onConfirm: (v: { reasonId: number | null; description: string; attachment: File | null }) => Promise<void>;
}) {
  const reasons = useReasons(reasonType);
  const [reasonId, setReasonId] = useState<number | null>(null);
  const [description, setDescription] = useState('');
  const [attachment, setAttachment] = useState<File | null>(null);
  const s = useSubmit();
  const reject = decision === Decision.Reject;
  const rejectRequired = reject && !optionalReject;
  const title = `${reject ? 'رد' : 'تأیید'} ${count > 1 ? `گروهی (${count} مورد)` : 'درخواست'}`;
  const errors = {
    reason: rejectRequired ? requiredMsg(reasonId, 'انتخاب دلیل رد الزامی است.') : null,
    description: rejectRequired ? requiredMsg(description, 'درج توضیحات برای رد الزامی است.')
      : isRequired ? requiredMsg(description, 'برای تصمیم ادمین، درج توضیحات الزامی است.') : null,
    attachment: isRequired && withAttachment ? requiredMsg(attachment, 'برای تصمیم ادمین، الصاق فایل الزامی است.') : null,
  };
  return (
    <Modal title={title} onClose={onCancel}>
      {reject && (
        <Field label={optionalReject ? 'دلیل رد (اختیاری)' : 'دلیل رد'} required={rejectRequired} error={s.fieldError(errors.reason)}>
          {(id, a11y) => (
            <select id={id} {...a11y} value={reasonId ?? ''} onChange={(e) => setReasonId(e.target.value ? Number(e.target.value) : null)}>
              <option value="">— انتخاب کنید —</option>
              {reasons.map((r) => <option key={r.id} value={r.id}>{r.title}</option>)}
            </select>
          )}
        </Field>
      )}
      <Field label={rejectRequired || isRequired ? 'توضیحات (الزامی)' : 'توضیحات (اختیاری)'} required={rejectRequired || isRequired} error={s.fieldError(errors.description)}>
        {(id, a11y) => <textarea id={id} {...a11y} value={description} onChange={(e) => setDescription(e.target.value)} maxLength={1000} />}
      </Field>
      {withAttachment && (
        <Field label={isRequired ? 'پیوست مستند (الزامی)' : 'پیوست مستند (اختیاری)'} required={isRequired} error={s.fieldError(errors.attachment)}>
          {(id, a11y) => <input id={id} {...a11y} type="file" accept=".pdf,.jpg,.jpeg,.png" onChange={(e) => setAttachment(e.target.files?.[0] ?? null)} />}
        </Field>
      )}
      <Alert>{s.alertText(errors)}</Alert>
      <div className="actions">
        <button type="button" className={`btn ${reject ? 'danger' : ''}`} disabled={s.busy}
          onClick={() => void s.submit(() => onConfirm({ reasonId, description, attachment }), undefined, errors)}>
          {reject ? 'ثبت رد' : 'ثبت تأیید'}
        </button>
        <button type="button" className="btn ghost" onClick={onCancel}>انصراف</button>
      </div>
    </Modal>
  );
}
