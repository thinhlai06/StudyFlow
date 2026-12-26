import { useEffect, useState, useSyncExternalStore } from 'react'
import { ArrowLeft, CalendarDays, Check, Eye, EyeOff, KeyRound, Lock, MapPin, Package, Pencil, ShieldCheck } from 'lucide-react'
import { expired, subscribe } from '../../shared/apiClient'
import { AccessibleDialog, BlurredPrivacyImage, ChainOfCustodyStrip, NoticeBanner } from '../../shared/components'
import { reportLabel, StatusLabelMap } from '../../shared/StatusLabelMap'
import { session } from '../auth/client'
import { MaskedBadge } from './FoundReport'
import { message } from './LostReport'
import { photoUrl, reportRequest, vietnamTime, type Detail, type Photo } from './reportClient'
import './detail.css'

function Gallery({item}: {item: Detail}) {
  const [index, setIndex] = useState(0)
  const [original, setOriginal] = useState(false)
  const photo = item.images[index]
  if (!photo) return <div className="detail-no-image"><Package size={36} aria-hidden="true" />Tin này chưa có ảnh</div>
  const allow = item.isOwner && item.type === 'FOUND' && photo.isBlurred
  return <section className="detail-gallery" aria-label="Ảnh đồ vật">
    <div className="detail-stage">
      {allow && original ? <Original key={photo.id} id={item.id} photo={photo} /> :
        <BlurredPrivacyImage {...photo} alt={'Ảnh đồ vật số ' + (index + 1)}
          card={item.categoryCode === 'DOCUMENTS_CARDS'} renew={() => photoUrl(item.id,photo.id,'public')} />}
    </div>
    {item.images.length > 1 && <div className="detail-picker" role="group" aria-label="Chọn ảnh">
      {item.images.map((image,n) => <button key={image.id} aria-pressed={n === index}
        onClick={() => { setOriginal(false); setIndex(n) }}>Ảnh {n+1}</button>)}
    </div>}
    {allow && <button className="detail-toggle" onClick={() => setOriginal(!original)}>
      {original ? <><EyeOff size={18} aria-hidden="true" />Ẩn ảnh gốc</> :
        <><Eye size={18} aria-hidden="true" />Xem ảnh gốc của tôi</>}
    </button>}
  </section>
}

function Original({id,photo}: {id: string, photo: Photo}) {
  const [url, setUrl] = useState('')
  const [failed, setFailed] = useState(false)
  useEffect(() => {
    let active = true
    photoUrl(id,photo.id,'orig').then(value => { if (active) setUrl(value) })
      .catch(() => { if (active) setFailed(true) })
    return () => { active = false }
  }, [id,photo.id])
  if (failed) return <NoticeBanner tone="rust">Chưa thể xem ảnh gốc. Hãy ẩn ảnh và thử lại.</NoticeBanner>
  if (!url) return <p role="status">Đang tải ảnh gốc…</p>
  return <BlurredPrivacyImage previewUrl={url} alt="Ảnh gốc của bạn" isBlurred={false}
    renew={() => photoUrl(id,photo.id,'orig')} />
}

function PrivateInfo({item}: {item: Detail}) {
  const [visible, setVisible] = useState(false)
  const fields = item.ownerDetails
  if (!item.isOwner || !fields) return null
  const entries = [
    ['Ghi chú chứng minh', fields.privateProofNote],
    ['Ghi chú bí mật', fields.secretVerificationNote],
    ['Nơi tiếp nhận', fields.deskName],
    ['Vị trí lưu giữ', fields.deskLockerDetail],
    ['Liên hệ', fields.finderContactInfo],
    ['Hẹn bàn giao', fields.preferredMeetupNote],
  ].filter(([,value]) => value)
  if (!entries.length) return null
  return <section className="detail-private">
    <button aria-expanded={visible} onClick={() => setVisible(!visible)}>
      <Lock size={16} aria-hidden="true" />Thông tin riêng của bạn</button>
    {visible && <dl>{entries.map(([label,value]) =>
      <div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}</dl>}
  </section>
}

function OwnerActions({item, onChange}: {item: Detail, onChange: (next: Detail) => void}) {
  const [resolution, setResolution] = useState('')
  const [busy,setBusy] = useState(false)
  const [error,setError] = useState('')
  const path = '/reports/' + item.id
  async function confirm() {
    if (busy) return
    setBusy(true)
    setError('')
    try {
      onChange(await reportRequest('/' + item.id + '/close','POST',{resolution}))
    } catch (err) { setError(message(err)) } finally { setBusy(false) }
  }
  if (item.status !== 'OPEN') return null
  return <div className="detail-actions">
    <a href={path + '/edit'}><Pencil size={16} aria-hidden="true" />Sửa</a>
    {item.type === 'LOST' && <button className="cf-action" onClick={() => setResolution('RESOLVED')}>
      <Check size={16} aria-hidden="true" />Đã tìm thấy đồ</button>}
    <button onClick={() => setResolution('CLOSED')}>Đóng tin</button>
    {resolution && <AccessibleDialog title="Xác nhận thay đổi"
      onDismiss={() => { if (!busy) { setResolution(''); setError('') } }}>
      <p>{resolution === 'CLOSED' ? 'Đóng và ẩn tin khỏi bảng tin?' : 'Bạn đã tìm lại được đồ?'} Bạn sẽ không thể sửa tin này nữa.</p>
      {error && <NoticeBanner tone="rust">{error}</NoticeBanner>}
      <button className="cf-action" disabled={busy} onClick={confirm}>Xác nhận</button>
    </AccessibleDialog>}
  </div>
}

function VisitorActions({item, signedIn}: {item: Detail, signedIn: boolean}) {
  const query = new URLSearchParams(location.search)
  const lost = query.get('lostReportId') ?? ''
  const linked = query.get('foundReportId') === item.id && lost !== item.id &&
    /^[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}$/i.test(lost)
  const [guide, setGuide] = useState(linked)
  const login = (path: string) => '/login?next=' + encodeURIComponent(path)
  if (item.type === 'LOST' && item.status === 'OPEN') {
    const params = new URLSearchParams({type:'FOUND',hintLostReportId:item.id,categoryCode:item.categoryCode})
    if (item.zoneCode) params.set('zoneCode',item.zoneCode)
    const path = '/reports/new?' + params
    return <a href={signedIn ? path : login(path)} className="cf-action">
      <KeyRound size={18} aria-hidden="true" />Tôi nhặt được món này</a>
  }
  if (item.type !== 'FOUND' || !['OPEN','UNDER_VERIFICATION'].includes(item.status)) return null
  if (!signedIn) return <a href={login('/reports/' + item.id)} className="cf-action">Đăng nhập để gửi xác minh</a>
  if (!item.canSubmitClaim) return null
  return <>
    <button className="cf-action" onClick={() => setGuide(true)}>
      <ShieldCheck size={18} aria-hidden="true" />Gửi xác minh</button>
    {guide && <AccessibleDialog title="Chuẩn bị bằng chứng" onDismiss={() => setGuide(false)}>
      {linked && <a className="detail-back" href={'/reports/' + lost}>Xem tin báo mất liên kết</a>}
      <p>Hãy chuẩn bị một đặc điểm chỉ bạn biết, như vết xước hoặc vật bên trong. Ảnh bạn chụp trước khi mất đồ cũng giúp đối chiếu.</p>
      <p>Chỉ bạn và Kiểm duyệt viên được xem bằng chứng. Chưa có yêu cầu nào được gửi từ đây.</p>
    </AccessibleDialog>}
  </>
}

function View({initial,signedIn}: {initial: Detail, signedIn: boolean}) {
  const [item,setItem] = useState(initial)
  const found = item.type === 'FOUND'
  const time = vietnamTime(item.occurredAt)
  return <>
    <h1>{item.title}</h1>
    <div className="detail-meta">
      <strong className={found ? 'detail-found' : 'detail-lost'}>{found ? 'Nhặt được' : 'Báo mất'}</strong>
      <span>{item.caseCode}</span>
      <span>{reportLabel(item.status,item.type)}</span>
    </div>
    <div className="detail-layout">
      <Gallery item={item} />
      <div className="detail-body">
        <ChainOfCustodyStrip type={item.type} status={item.status} mode={item.handoverMode ?? undefined} />
        {found && item.status === 'UNDER_VERIFICATION' && <NoticeBanner tone="indigo">
          Món đồ đang có yêu cầu chờ duyệt. Nếu đây là đồ của bạn, bạn vẫn có thể gửi bằng chứng để Kiểm duyệt viên đối chiếu.
        </NoticeBanner>}
        <div className="detail-facts">
          <p><MapPin aria-hidden="true" size={18} />{item.zoneName ?? 'Chưa rõ khu vực'}</p>
          <p><CalendarDays aria-hidden="true" size={18} /><time dateTime={item.occurredAt}>
            {time.slice(11)} · {time.slice(0,10).split('-').reverse().join('/')}
          </time></p>
          <p><Package aria-hidden="true" size={18} />{item.categoryName}</p>
          {item.categoryCode === 'DOCUMENTS_CARDS' && <MaskedBadge value={item.maskedIdentifier?.replace(/^\*{4,}/,'***')} />}
          {item.handoverMode && <p><ShieldCheck aria-hidden="true" size={18} />{StatusLabelMap.handover[item.handoverMode]}</p>}
        </div>
        <section><h2>Mô tả đồ vật</h2><p className="detail-description">{item.publicDescription || 'Chưa có mô tả thêm.'}</p></section>
        {item.isOwner && signedIn ? <>
          <PrivateInfo item={item} />
          <OwnerActions item={item} onChange={setItem} />
        </> : <VisitorActions item={item} signedIn={signedIn} />}
      </div>
    </div>
  </>
}

export function ReportDetail({id}: {id: string}) {
  const [view, setView] = useState<{item: Detail, signedIn: boolean}>()
  const [error, setError] = useState('')
  const ended = useSyncExternalStore(subscribe, expired)
  useEffect(() => {
    let active = true
    async function load() {
      const user = await session()
      if (!active) return
      const item = await reportRequest('/' + id)
      if (active) setView({item,signedIn: Boolean(user)})
    }
    function restore(event: PageTransitionEvent) {
      if (event.persisted) location.reload()
    }
    window.addEventListener('pageshow',restore)
    load().catch(err => { if (active) setError(message(err)) })
    return () => { active = false; window.removeEventListener('pageshow',restore) }
  }, [id])
  const failed = error || (ended && view?.signedIn ? 'Phiên đã hết hạn. Hãy tải lại tin.' : '')
  return <main className="detail">
    <a className="detail-back" href="/"><ArrowLeft size={18} aria-hidden="true" />Bảng tin</a>
    {failed ? <NoticeBanner tone="rust">{failed}<button onClick={() => location.reload()}>Thử lại</button></NoticeBanner>
      : !view ? <div role="status">Đang tải tin…<div className="cf-skeleton" /></div>
        : <View initial={view.item} signedIn={view.signedIn} />}
  </main>
}
