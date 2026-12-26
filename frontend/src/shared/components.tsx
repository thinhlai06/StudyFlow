import { useEffect, useId, useRef, useState, useSyncExternalStore, type ReactNode } from 'react'
import { AlertTriangle, ImageOff, Info, Loader2, Shield, ShieldCheck, X } from 'lucide-react'
import { slowRequest, subscribe } from './apiClient'
import { reportLabel, type ReportStatus, type StatusLabelMap } from './StatusLabelMap'

type Tone = 'ochre' | 'teal' | 'rust' | 'indigo'
export function NoticeBanner({ tone, children, spinning }: { tone: Tone, children: ReactNode, spinning?: boolean }) {
  const Icon = spinning ? Loader2 : tone === 'rust' ? AlertTriangle : tone === 'teal' ? ShieldCheck : Info
  return <div className={'cf-notice cf-' + tone} role={tone === 'rust' ? 'alert' : 'status'}>
    <Icon className={spinning ? 'cf-spin' : undefined} size={16} aria-hidden="true" />
    <div>{children}</div>
  </div>
}

export function ColdStartBanner() {
  const slow = useSyncExternalStore(subscribe, slowRequest)
  if (!slow) return null
  return <div className="cf-cold">
    <NoticeBanner tone="ochre" spinning>
      Máy chủ miễn phí đang khởi động lại. Bạn có thể cần chờ 15–30 giây.
      <button onClick={() => location.reload()} type="button">Thử lại</button>
    </NoticeBanner>
    <div aria-hidden="true" className="cf-skeleton" />
  </div>
}

export function AccessibleDialog({ title, onDismiss, children }: {
  title: string, onDismiss: () => void, children: ReactNode
}) {
  const heading = useId()
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const el = ref.current!
    const previous = document.activeElement
    el.showModal()
    return () => {
      el.close()
      if (previous instanceof HTMLElement) previous.focus()
    }
  }, [])
  return <dialog className="cf-dialog" ref={ref} aria-labelledby={heading}
    onCancel={e => { e.preventDefault(); onDismiss() }}>
    <header><h2 id={heading}>{title}</h2>
      <button type="button" aria-label="Đóng hộp thoại" onClick={onDismiss}><X size={20} /></button>
    </header>
    {children}
  </dialog>
}

export function ChainOfCustodyStrip({ type, status, mode }: {
  type: 'FOUND' | 'LOST', status: ReportStatus, mode?: keyof typeof StatusLabelMap.handover
}) {
  if (status === 'CLOSED' || status === 'REMOVED') return <p className={'cf-end' + (status === 'REMOVED' ? ' cf-removed' : '')}>
    {reportLabel(status, type)}
  </p>
  const start = mode === 'DROPPED_AT_DESK' ? 'Tiếp nhận quầy' : 'Người nhặt tạm giữ'
  const labels = type === 'LOST' ? ['Đang tìm kiếm', 'Đã tìm thấy'] : [start, 'Đối chiếu', 'Chờ trao trả', 'Hoàn tất']
  const current = status === 'RESOLVED' ? labels.length - 1 : status === 'AWAITING_HANDOVER' ? 2 :
    status === 'UNDER_VERIFICATION' ? 1 : 0
  return <ol className="cf-chain" aria-label="Tiến trình">
    {labels.map((label,i) => <li key={label} aria-current={i === current ? 'step' : undefined}
      className={i <= current ? 'cf-reached' : ''}>{label}</li>)}
  </ol>
}

type PhotoProps = {
  previewUrl: string, alt: string, isBlurred: boolean, card?: boolean, renew?: () => Promise<string>
}
export function BlurredPrivacyImage(props: PhotoProps) {
  return <Preview key={props.previewUrl} {...props} />
}
function Preview({previewUrl, alt, isBlurred, card, renew}: PhotoProps) {
  const [url, setUrl] = useState(previewUrl)
  const [failed, setFailed] = useState(false)
  const [attempt, setAttempt] = useState(0)
  const [busy, setBusy] = useState(false)
  async function retry() {
    if (busy) return
    setBusy(true)
    try {
      const next = renew ? await renew() : previewUrl
      if (!next) throw new Error()
      setUrl(next)
      setAttempt(n => n + 1)
      setFailed(false)
    } catch { setFailed(true) } finally { setBusy(false) }
  }
  return <div className="cf-photo">
    {failed ? <button type="button" disabled={busy} onClick={retry}>
      <ImageOff size={20} aria-hidden="true" />Tải lại
    </button> : <>
      <img key={attempt} alt={alt} src={url} onError={() => attempt ? setFailed(true) : retry()} />
      {isBlurred && <span role="note" aria-label={card ? 'Đã che mã số sinh viên' : 'Ảnh đã được che mờ'}>
        <Shield size={16} aria-hidden="true" />{card ? 'Che MSSV' : 'Đã che mờ'}
      </span>}
    </>}
  </div>
}
