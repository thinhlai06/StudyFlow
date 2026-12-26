import { useId, useState } from 'react'
import { ArchiveX, Undo2 } from 'lucide-react'
import { AccessibleDialog, NoticeBanner } from '../../shared/components'
import { failure, review, type Case } from './review'
import './workbench.css'

type Action = {
  kind: 'revoke', id: string, name: string, done: (item: Case) => void
} | {
  kind: 'remove', id: string, type: 'FOUND' | 'LOST', name: string, done: () => void
}

const samples = ['Quá 72 giờ không đến', 'Sai Thẻ SV', 'Sai sót đối chiếu']

export function Removal(action: Action) {
  const [open, setOpen] = useState(false)
  const revoke = action.kind === 'revoke'
  const Icon = revoke ? Undo2 : ArchiveX
  const title = revoke ? 'Thu hồi phê duyệt' : 'Gỡ tin'
  return <>
    <button className="review-tool removal-trigger" onClick={() => setOpen(true)}>
      <Icon size={17} aria-hidden="true" />{title}
    </button>
    {open && <ReasonDialog action={action} title={title} close={() => setOpen(false)} />}
  </>
}

function ReasonDialog({action, title, close}: {action: Action, title: string, close: () => void}) {
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const hint = useId()
  const revoke = action.kind === 'revoke'
  const length = Array.from(reason.trim()).length
  const invalid = length < 10 || length > 1000
  async function submit() {
    if (busy || error || invalid) return
    setBusy(true)
    const data = {reason: reason.trim()}
    try {
      if (action.kind === 'revoke') {
        action.done(await review<Case>('claims/' + action.id + '/revoke', data))
      } else {
        await review('reports/' + action.id + '/remove', data)
        action.done()
      }
      close()
    } catch (e) {
      setError(failure(e))
      setBusy(false)
    }
  }
  return <AccessibleDialog title={title} onDismiss={() => { if (!busy) close() }}>
    <div className="review-decision removal">
      <strong>{revoke ? 'Người nhận' : 'Tin đăng'} · {action.name}</strong>
      <NoticeBanner tone={revoke ? 'ochre' : 'rust'}>
        {revoke ? 'Mã bàn giao sẽ hết hiệu lực. Các yêu cầu tạm giữ sẽ trở lại trạng thái trước khi duyệt.'
          : action.type === 'FOUND'
            ? 'Ảnh tin và ảnh bằng chứng sẽ bị xóa. Các yêu cầu đang xử lý sẽ bị hủy. Thao tác này không thể hoàn tác.'
            : 'Ảnh tin mất sẽ bị xóa. Các yêu cầu liên quan vẫn được giữ và sẽ tách khỏi tin này. Thao tác này không thể hoàn tác.'}
      </NoticeBanner>
      {revoke && <div className="removal-options" role="group" aria-label="Lý do thường gặp">
        {samples.map(sample => <button key={sample} className="review-tool" disabled={busy}
          aria-pressed={reason === sample} onClick={() => setReason(sample)}>{sample}</button>)}
      </div>}
      <div>
        <label>Lý do<textarea rows={3} aria-describedby={hint} maxLength={1000}
          disabled={busy} value={reason} onChange={event => setReason(event.target.value)} /></label>
        <small id={hint}>Từ 10 đến 1000 ký tự. {revoke ? 'Người nhận sẽ thấy lý do này.' : 'Không ghi thông tin riêng tư.'}</small>
      </div>
      {error ? <NoticeBanner tone="rust">{error}
        <button className="review-tool" onClick={() => location.reload()}>Tải lại trạng thái</button>
      </NoticeBanner> : <button className="cf-action" disabled={busy || invalid} onClick={submit}>
        {busy ? 'Đang xử lý…' : revoke ? 'Xác nhận thu hồi' : 'Xác nhận gỡ tin'}
      </button>}
    </div>
  </AccessibleDialog>
}
