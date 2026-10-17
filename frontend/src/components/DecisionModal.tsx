import { useState } from 'react';
import { Decision, ReasonType } from '../api/types';
import { Alert, Field, Modal, SubmitButton, useReasons } from './ui';

/** مدال تأیید/رد (تکی یا گروهی): رد ← دلیل از فهرست و توضیح الزامی؛ یکسان برای همه (قاعدهٔ ۷). */
export function DecisionModal({ decision, count, onCancel, onConfirm, withAttachment, reasonType = ReasonType.LoanReject }: {
  decision: Decision; count: number; onCancel: () => void; withAttachment?: boolean; reasonType?: ReasonType;
  onConfirm: (v: { reasonId: number | null; description: string; attachment: File | null }) => Promise<void>;
}) {
  const reasons = useReasons(reasonType);
  const [reasonId, setReasonId] = useState<number | null>(null);
  const [description, setDescription] = useState('');
  const [attachment, setAttachment] = useState<File | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const reject = decision === Decision.Reject;
  const title = `${reject ? 'رد' : 'تأیید'} ${count > 1 ? `گروهی (${count} مورد)` : 'درخواست'}`;
  return (
    <Modal title={title} onClose={onCancel}>
      {reject && (
        <Field label="دلیل رد" required>
          {(id) => (
            <select id={id} value={reasonId ?? ''} onChange={(e) => setReasonId(e.target.value ? Number(e.target.value) : null)}>
              <option value="">— انتخاب کنید —</option>
              {reasons.map((r) => <option key={r.id} value={r.id}>{r.title}</option>)}
            </select>
          )}
        </Field>
      )}
      <Field label={reject ? 'توضیحات (الزامی)' : 'توضیحات (اختیاری)'}>
        {(id) => <textarea id={id} value={description} onChange={(e) => setDescription(e.target.value)} maxLength={1000} />}
      </Field>
      {withAttachment && (
        <Field label="پیوست مستند (اختیاری)">
          {(id) => <input id={id} type="file" accept=".pdf,.jpg,.jpeg,.png" onChange={(e) => setAttachment(e.target.files?.[0] ?? null)} />}
        </Field>
      )}
      <Alert>{error}</Alert>
      <div className="form-actions">
        <SubmitButton busy={busy} type="button" className={`btn ${reject ? 'danger' : ''}`} onClick={async () => {
          if (reject && !reasonId) { setError('انتخاب دلیل رد الزامی است.'); return; }
          if (reject && !description.trim()) { setError('درج توضیحات برای رد الزامی است.'); return; }
          setBusy(true); setError(null);
          try { await onConfirm({ reasonId, description, attachment }); } catch (e) { setError((e as Error).message); } finally { setBusy(false); }
        }}>{reject ? 'ثبت رد' : 'ثبت تأیید'}</SubmitButton>
        <button type="button" className="btn ghost" onClick={onCancel}>انصراف</button>
      </div>
    </Modal>
  );
}
