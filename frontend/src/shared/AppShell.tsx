import { useEffect, useState, useSyncExternalStore, type ReactNode } from 'react'
import { ClipboardList, Handshake, LayoutDashboard, LogOut, Newspaper, Plus, ScanSearch,
  ShieldCheck, UserRound, type LucideIcon } from 'lucide-react'
import { session, signOut, type Profile } from '../features/auth/client'
import { NotificationPopover } from '../features/notifications/NotificationPopover'
import { expired, loginTarget, subscribe } from './apiClient'
import { AccessibleDialog, NoticeBanner } from './components'
import './shell.css'

type Destination = [string, string, LucideIcon]
const feed: Destination = ['Bảng tin', '/', Newspaper]
const matches: Destination = ['Gợi ý khớp', '/matches', ScanSearch]
const mine: Destination = ['Của tôi', '/me', UserRound]
const create: Destination = ['Đăng tin', '/reports/new', Plus]
const dashboard: Destination = ['Tổng quan', '/moderation/dashboard', LayoutDashboard]
const queue: Destination = ['Hàng đợi', '/moderation/queue', ClipboardList]
const handover: Destination = ['Bàn giao', '/moderation/queue?tab=AWAITING_HANDOVER', Handshake]

function links(items: Destination[], count = 0) {
  return items.map(([title, path, Icon]) => {
    const current = path.includes('?') ? path === location.pathname + location.search :
      path === location.pathname && !(path === queue[1] && location.search === '?tab=AWAITING_HANDOVER')
    return <a href={path} key={title} aria-current={current ? 'page' : undefined}>
      <Icon size={20} aria-hidden="true" /><span>{title}{path === matches[1] && count > 0 ? ' (' + count + ')' : ''}</span>
    </a>
  })
}

type NavProps = {
  role?: Profile['role'], name?: string, onLogout?: () => void, count?: number
}
export function Navigation({ role, name, onLogout, count }: NavProps) {
  const staff = role === 'MODERATOR'
  const [account, setAccount] = useState(false)
  const mobile: Destination[] = staff ? [queue, handover, feed, dashboard] : role ? [feed, matches, create, mine] :
    [feed, ['Đăng tin', '/login?next=%2Freports%2Fnew', Plus], ['Tài khoản', '/login', UserRound]]
  return <>
    <header className="cf-top">
      <a href="/" className="cf-logo"><ShieldCheck size={25} aria-hidden="true" />CampusFind</a>
      {!staff && <nav className="cf-tabs" aria-label="Điều hướng chính">
        {links(role ? [feed, matches, mine] : [feed], count)}
      </nav>}
      <div className="cf-tools">
        {!role ? <>
          <a href="/login">Đăng nhập</a><a className="cf-signup" href="/register">Đăng ký</a>
        </> : <>
          {staff ? <div className="cf-quick">{links([dashboard])}</div> :
            <a className="cf-create" href="/reports/new"><Plus size={16} aria-hidden="true" />Đăng tin</a>}
          <NotificationPopover />
          <button type="button" className="cf-profile" onClick={() => setAccount(true)}>
            <UserRound size={18} aria-hidden="true" />
            <span className="cf-profile-label">Tài khoản</span>{' '}
            <span className="cf-profile-name">{name}</span>
          </button>
          <button className="cf-logout" type="button" aria-label="Đăng xuất" title="Đăng xuất" onClick={onLogout}>
            <LogOut size={18} />
          </button>
        </>}
      </div>
    </header>
    {staff && <nav className={'cf-side' + (location.pathname.startsWith('/moderation/reports/') ? ' cf-compact' : '')}
      aria-label="Kiểm duyệt">{links([queue, dashboard, feed])}</nav>}
    <nav className="cf-bottom" aria-label="Điều hướng di động">{links(mobile)}</nav>
    {account && role && <AccessibleDialog title="Tài khoản" onDismiss={() => setAccount(false)}>
      <p>{name}</p>
      <button className="cf-action" onClick={() => { setAccount(false); onLogout?.() }}>
        <LogOut size={16} aria-hidden="true" />Đăng xuất
      </button>
    </AccessibleDialog>}
  </>
}

export function AppShell({children}: {children: ReactNode}) {
  const [user, setUser] = useState<Profile | null>()
  const [error, setError] = useState('')
  const [demo, setDemo] = useState(false)
  const ended = useSyncExternalStore(subscribe, expired)
  const current = ended ? null : user
  const target = loginTarget(location.pathname, location.search)
  useEffect(() => {
    let active = true
    session().then(profile => {
      if (!active) return
      if (!profile && target && !expired()) location.replace(target)
      setUser(profile)
    }).catch(() => { if (active) setError('Chưa thể kiểm tra phiên đăng nhập.') })
    fetch('/health').then(response => response.json()).then(data => {
      if (active) setDemo(data.demoMode === true)
    }).catch(() => { /* Independent of the session and catalog. */ })
    return () => { active = false }
  }, [target])
  async function logout() {
    try {
      await signOut()
      location.replace('/')
    } catch { setError('Chưa thể đăng xuất. Vui lòng thử lại.') }
  }
  return <div className={'cf-shell' + (current?.role === 'MODERATOR' ? ' cf-staff' : '')}>
    <Navigation role={current ? current.role ?? 'USER' : undefined} name={current?.fullName} onLogout={logout}
      key={current?.id} />
    <div className="cf-body">
      {demo && <NoticeBanner tone="indigo">Bản thử nghiệm học thuật. Vui lòng không nhập thông tin cá nhân thật.</NoticeBanner>}
      {error && <NoticeBanner tone="rust">{error} <button onClick={() => location.reload()}>Thử lại</button></NoticeBanner>}
      {target && !current ? <div className="cf-skeleton" aria-label="Đang kiểm tra phiên" /> : children}
    </div>
  </div>
}
