import { useState } from 'react';
import { Decision, ReasonType } from '../api/types';
import { Alert, Field, Modal, useReasons } from './ui';

/**
 * مدال تأیید/رد (تکی یا گروهی): رد ← دلیل از فهرست و توضیح الزامی؛ یکسان برای همه (قاعدهٔ ۷).
 * required (US-A6، تصمیم ادمین): توضیحات و پیوست فایل در تأیید و رد هر دو الزامی است.
 */
export function DecisionModal({ decision, count, onCancel, onConfirm, withAttachment, required = false, reasonType = ReasonType.LoanReject }: {
  decision: Decision; count: number; onCancel: () => void; withAttachment?: boolean; required?: boolean; reasonType?: ReasonType;
  onConfirm: (v: { reasonId: number | null; description: string; attachment: File | null }) => Promise<void>;
}) {
  const reasons = useReasons(reasonType);
  const [reasonId, setReasonId] = useState<number | null>(null);
  const [description, setDescription] = useState('');
  const [attachment, setAttachment] = useState<File | null>(null);
  const [error, setError] = useState<string | null>(null);
  const reject = decision === Decision.Reject;
  const title = `${reject ? 'رد' : 'تأیید'} ${count > 1 ? `گروهی (${count} مورد)` : 'درخواست'}`;
  return (
    <Modal title={title} onClose={onCancel}>
      {reject && (
        <Field label="دلیل رد">
          {(id) => (
            <select id={id} value={reasonId ?? ''} onChange={(e) => setReasonId(e.target.value ? Number(e.target.value) : null)}>
              <option value="">— انتخاب کنید —</option>
              {reasons.map((r) => <option key={r.id} value={r.id}>{r.title}</option>)}
            </select>
          )}
        </Field>
      )}
      <Field label={reject || required ? 'توضیحات (الزامی)' : 'توضیحات (اختیاری)'}>
        {(id) => <textarea id={id} value={description} onChange={(e) => setDescription(e.target.value)} maxLength={1000} />}
      </Field>
      {withAttachment && (
        <Field label={required ? 'پیوست مستند (الزامی)' : 'پیوست مستند (اختیاری)'}>
          {(id) => <input id={id} type="file" accept=".pdf,.jpg,.jpeg,.png" onChange={(e) => setAttachment(e.target.files?.[0] ?? null)} />}
        </Field>
      )}
      <Alert>{error}</Alert>
      <div className="actions">
        <button type="button" className={`btn ${reject ? 'danger' : ''}`} onClick={async () => {
          if (reject && !reasonId) { setError('انتخاب دلیل رد الزامی است.'); return; }
          if (reject && !description.trim()) { setError('درج توضیحات برای رد الزامی است.'); return; }
          if (required && !description.trim()) { setError('برای تصمیم ادمین، درج توضیحات الزامی است.'); return; }
          if (required && withAttachment && !attachment) { setError('برای تصمیم ادمین، الصاق فایل الزامی است.'); return; }
          try { await onConfirm({ reasonId, description, attachment }); } catch (e) { setError((e as Error).message); }
        }}>{reject ? 'ثبت رد' : 'ثبت تأیید'}</button>
        <button type="button" className="btn ghost" onClick={onCancel}>انصراف</button>
      </div>
    </Modal>
  );
}
