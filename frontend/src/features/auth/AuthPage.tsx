import { useEffect, useState, type FormEvent } from 'react'
import { ArrowLeft, ArrowRight, Backpack, Eye, EyeOff, Info, KeyRound, LockKeyhole, Mail,
  MapPin, ShieldCheck, UserRound } from 'lucide-react'
import { returnPath, session, signOut, submitCredentials, type Profile } from './client'
import './auth.css'

export function AccountLinks() {
  const [user, setUser] = useState<Profile | null>(null)
  const [error, setError] = useState('')
  useEffect(() => {
    session().then(setUser).catch(() => setError('Chưa thể kiểm tra phiên đăng nhập.'))
  }, [])
  return <nav className="auth-links" aria-label="Tài khoản">
    {user ? <>
      <span>{user.fullName}</span>
      <button onClick={() => {
        setError('')
        signOut().then(() => setUser(null)).catch(() => setError('Chưa thể đăng xuất. Vui lòng thử lại.'))
      }}>Đăng xuất</button>
    </> : <><a href="/login">Đăng nhập</a><a href="/register">Đăng ký</a></>}
    {error && <p role="alert">{error}</p>}
  </nav>
}

function CampusArt() {
  return <aside className="auth-story" aria-hidden="true">
    <div className="auth-map">
      <div className="auth-orbit">
        <Backpack size={90} />
        <span className="pin-one"><KeyRound size={26} /></span>
        <span className="pin-two"><MapPin size={28} /></span>
      </div>
    </div>
    <p>Đồ thất lạc,<br />có nơi tìm lại.</p>
    <span>Đăng tin, tìm đồ và xác minh quyền sở hữu trong khuôn viên trường.</span>
  </aside>
}

export function AuthPage({ register }: { register: boolean }) {
  const [demo, setDemo] = useState(false)
  const [visible, setVisible] = useState(false)
  const [email, setEmail] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const next = returnPath(location.search)
  const switchPath = (register ? '/login' : '/register') + (next ? '?next=' + encodeURIComponent(next) : '')
  useEffect(() => {
    let active = true
    fetch('/health').then(response => response.json()).then(data => {
      if (active) setDemo(data.demoMode === true)
    }).catch(() => { if (active) setError('Chưa kết nối được máy chủ. Vui lòng tải lại trang.') })
    return () => { active = false }
  }, [])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const data = new FormData(event.currentTarget)
    setBusy(true)
    setError('')
    try {
      await submitCredentials(register, data)
      location.assign(next || '/')
    } catch (err) {
      setError(err instanceof Error && !(err instanceof TypeError) ? err.message :
        'Kết nối bị gián đoạn. Kiểm tra mạng và thử lại.')
      setBusy(false)
    }
  }

  return <div className="auth-page">
    <header className="auth-bar">
      <a className="auth-brand" href="/"><ShieldCheck size={24} aria-hidden="true" />CampusFind</a>
      <a href="/"><ArrowLeft size={16} aria-hidden="true" />Bảng tin</a>
    </header>
    <main className="auth-layout">
      <CampusArt />
      <section className="auth-panel" aria-labelledby="auth-heading">
        <h1 id="auth-heading">{register ? 'Tạo tài khoản' : 'Đăng nhập'}</h1>
        <p>{register ? 'Dùng email của bạn để tham gia CampusFind.' : 'Chào bạn trở lại với CampusFind.'}</p>
        {next && <div className="auth-note"><Info size={18} aria-hidden="true" />
          Sau khi {register ? 'đăng ký' : 'đăng nhập'}, bạn sẽ quay lại trang đang xem.
        </div>}
        {demo && <div className="auth-note demo-notice">
          <Info size={18} aria-hidden="true" />
          <div>Bản thử nghiệm học thuật. Vui lòng không nhập thông tin cá nhân thật.
            {!register && <button type="button" onClick={() => setEmail('student1@campusfind.local')}>
              Điền email sinh viên mẫu
            </button>}
          </div>
        </div>}
        <form onSubmit={submit}>
          {register && <div>
            <label htmlFor="full-name">Họ và tên</label>
            <div className="auth-field"><UserRound size={18} aria-hidden="true" />
              <input id="full-name" name="fullName" autoComplete="name" placeholder="Nguyễn An" minLength={2} maxLength={120} required />
            </div>
          </div>}
          <div>
            <label htmlFor="email">Email</label>
            <div className="auth-field"><Mail size={18} aria-hidden="true" />
              <input id="email" name="email" type="email" autoComplete="email" autoCapitalize="none" required
                maxLength={255} value={email} onChange={e => setEmail(e.target.value)} placeholder="ban@truong.edu.vn" />
            </div>
          </div>
          <div>
            <label htmlFor="password">Mật khẩu</label>
            <div className="auth-field"><LockKeyhole size={18} aria-hidden="true" />
              <input id="password" name="password" type={visible ? 'text' : 'password'} required
                autoComplete={register ? 'new-password' : 'current-password'} minLength={register ? 8 : 1}
                maxLength={128} placeholder={register ? 'Ít nhất 8 ký tự' : 'Nhập mật khẩu'} />
              <button type="button" aria-label={visible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                onClick={() => setVisible(!visible)}>
                {visible ? <EyeOff size={19} aria-hidden="true" /> : <Eye size={19} aria-hidden="true" />}
              </button>
            </div>
          </div>
          {error && <div role="alert" className="auth-note auth-error">{error}</div>}
          <button className="auth-primary" type="submit" disabled={busy}>
            {busy ? 'Đang xử lý…' : register ? 'Tạo tài khoản' : 'Đăng nhập'}
            <ArrowRight aria-hidden="true" size={18} />
          </button>
        </form>
        <div className="auth-switch">{register ? 'Đã có tài khoản?' : 'Chưa có tài khoản?'}{' '}
          <a href={switchPath}>{register ? 'Đăng nhập' : 'Đăng ký'}</a>
        </div>
      </section>
    </main>
  </div>
}
