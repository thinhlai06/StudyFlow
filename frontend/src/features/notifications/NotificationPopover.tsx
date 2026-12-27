import { useEffect, useRef, useState } from 'react'
import { AlertTriangle, BadgeCheck, Bell, CheckCheck, ChevronLeft, ChevronRight, ClipboardList, Clock,
  Info, MapPin, MessageCircleQuestion, ScanSearch, X, type LucideIcon } from 'lucide-react'
import { apiClient } from '../../shared/apiClient'
import { returnPath } from '../auth/client'
import './notifications.css'

const root = '/api/v1/notifications'
const icons: Record<string, LucideIcon> = {
  MATCH_FOUND: ScanSearch, LOST_HINT_FOUND: MapPin, CLAIM_SUBMITTED: ClipboardList,
  CLAIM_SUPPLEMENTED: ClipboardList, CLAIM_NEED_MORE_INFO: MessageCircleQuestion,
  CLAIM_APPROVED: BadgeCheck, CLAIM_REJECTED: Info, CLAIM_REVOKED: AlertTriangle,
  HANDOVER_COMPLETED: BadgeCheck, REPORT_REMOVED: AlertTriangle, REPORT_EXPIRED: Clock,
}
const when = new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh', hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit',
})

type Entry = {
  id: string, title: string, message: string, type: string, targetUrl: string, isRead: boolean, createdAt: string
}
type Inbox = { items: Entry[], unreadCount: number, meta: { page: number, totalPages: number } }

export function NotificationPopover() {
  const [open, setOpen] = useState(false)
  const [data, setData] = useState<Inbox>()
  const [page, setPage] = useState(1)
  const [retry, setRetry] = useState(0)
  const [error, setError] = useState<{ message: string, write?: { entry?: Entry } }>()
  const [saving, setSaving] = useState(false)
  const writing = useRef(false)
  const request = useRef<AbortController | null>(null)
  const trigger = useRef<HTMLButtonElement>(null)
  const panel = useRef<HTMLDivElement>(null)
  const unread = data?.unreadCount ?? 0
  const badge = unread > 9 ? '9+' : String(unread)

  useEffect(() => {
    let timer: number | undefined
    function stop() {
      window.clearInterval(timer)
      request.current?.abort()
      request.current = null
    }
    async function load() {
      if (document.visibilityState !== 'visible' || writing.current || request.current) return
      const controller = new AbortController()
      request.current = controller
      const signal = controller.signal
      try {
        const response = await apiClient(root + '?page=' + page + '&pageSize=20', { signal })
        if (!response.ok) throw new Error()
        const result: Inbox = await response.json()
        if (!signal.aborted) {
          setData(result)
          setError(undefined)
        }
      } catch {
        if (!signal.aborted) setError({ message: 'Chưa tải được thông báo.' })
      } finally {
        if (request.current === controller) request.current = null
      }
    }
    function sync() {
      if (document.visibilityState !== 'visible') return stop()
      window.clearInterval(timer)
      void load()
      timer = window.setInterval(load, 60000)
    }
    sync()
    document.addEventListener('visibilitychange', sync)
    window.addEventListener('focus', sync)
    return () => {
      stop()
      document.removeEventListener('visibilitychange', sync)
      window.removeEventListener('focus', sync)
    }
  }, [page, retry])

  function close() {
    setOpen(false)
    trigger.current?.focus()
  }
  useEffect(() => {
    if (!open) return
    panel.current?.focus()
    function escape(e: KeyboardEvent) { if (e.key === 'Escape') close() }
    function outside(e: PointerEvent) {
      if (e.target instanceof Node && !panel.current?.contains(e.target) &&
        !trigger.current?.contains(e.target)) setOpen(false)
    }
    document.addEventListener('keydown', escape)
    document.addEventListener('pointerdown', outside)
    return () => {
      document.removeEventListener('keydown', escape)
      document.removeEventListener('pointerdown', outside)
    }
  }, [open])

  async function read(entry?: Entry) {
    if (writing.current) return
    writing.current = true
    request.current?.abort()
    request.current = null
    setSaving(true)
    setError(undefined)
    try {
      const response = await apiClient(root + (entry ? '/' + entry.id + '/read' : '/read-all'),
        { method: entry ? 'PATCH' : 'POST' })
      if (!response.ok) throw new Error()
      if (entry) {
        const target = returnPath('?next=' + encodeURIComponent(entry.targetUrl))
        if (target) location.assign(target)
        else setError({ message: 'Không mở được liên kết này.' })
      } else {
        setData(previous => previous && ({ ...previous, unreadCount: 0,
          items: previous.items.map(item => ({ ...item, isRead: true })) }))
      }
    } catch {
      setError({ message: 'Chưa đánh dấu được thông báo. Vui lòng thử lại.', write: { entry } })
    }
    finally { writing.current = false; setSaving(false) }
  }

  return <div className="inbox">
    <button ref={trigger} type="button" aria-label={unread ? 'Thông báo ' + badge : 'Thông báo'}
      aria-haspopup="dialog" aria-expanded={open}
      aria-describedby={unread ? 'inbox-count' : undefined} onClick={() => setOpen(!open)}>
      <Bell size={20} aria-hidden="true" />
      {unread > 0 && <span className="inbox-badge" aria-hidden="true">{badge}</span>}
    </button>
    {unread > 0 && <span hidden id="inbox-count">{unread} chưa đọc</span>}
    {open && <div ref={panel} role="dialog" aria-label="Thông báo" className="inbox-panel" tabIndex={-1}>
      <header>
        <h2>Thông báo</h2>
        <button aria-label="Đóng thông báo" onClick={close}><X size={20} /></button>
      </header>
      {error && <div role="alert">{error.message}
        <button onClick={() => error.write ? read(error.write.entry) : setRetry(n => n + 1)}>Thử lại</button>
      </div>}
      {data && unread > 0 && <button className="inbox-all" onClick={() => read()} disabled={saving || data.meta.page !== page}>
        <CheckCheck size={16} aria-hidden="true" />Đánh dấu đã đọc tất cả
      </button>}
      {data?.meta.page !== page ? !error && <div role="status" className="cf-skeleton">Đang tải thông báo…</div> :
        !data.items.length ? <p>Chưa có thông báo.</p> : <ul>
          {data.items.map(item => {
            const Icon = icons[item.type] ?? Bell
            return <li key={item.id}>
              <button disabled={saving} className={item.isRead ? 'inbox-read' : 'inbox-new'}
                onClick={() => read(item)}>
                <Icon size={18} aria-hidden="true" />
                <span>
                  <strong>{item.title}</strong>
                  <span>{item.message}</span>
                  <time dateTime={item.createdAt}>{when.format(new Date(item.createdAt))}</time>
                  {!item.isRead && <small>Chưa đọc</small>}
                </span>
              </button>
            </li>
          })}
        </ul>}
      {data && data.meta.totalPages > 1 && <footer>
        <button aria-label="Trang trước" disabled={page < 2 || saving} onClick={() => setPage(page-1)}><ChevronLeft size={18} /></button>
        Trang {page} / {data.meta.totalPages}
        <button aria-label="Trang sau" disabled={page >= data.meta.totalPages || saving} onClick={() => setPage(page+1)}><ChevronRight size={18} /></button>
      </footer>}
    </div>}
  </div>
}
