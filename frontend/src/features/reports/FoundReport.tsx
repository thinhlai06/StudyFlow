import { useEffect, useRef, useState, type FormEvent } from 'react'
import { ArrowRight, Building2, HandHeart, Lock, Search, ShieldCheck, UserRound } from 'lucide-react'
import { AccessibleDialog, NoticeBanner } from '../../shared/components'
import { CatalogFields, useCatalog, type Catalog } from './CatalogFields'
import { LostForm, PhotoPicker, PiiGuardTextarea, ReportTitle, message } from './LostReport'
import { reportRequest, vietnamTime, type Report } from './reportClient'
import { VisionConsent } from './VisionConsent'
import './found.css'

export function ReportEditor({ id }: { id?: string }) {
  const { catalog, failure, retry } = useCatalog()
  const [initial, setInitial] = useState<Report | null>()
  const [error, setError] = useState('')
  useEffect(() => {
    let active = true
    async function load() {
      const item = id ? await reportRequest('/' + id) : null
      if (item && !item.isOwner) throw new Error('Bạn không thể sửa tin này.')
      if (active) setInitial(item)
    }
    load().catch(err => { if (active) setError(message(err)) })
    return () => { active = false }
  }, [id])
  const query = new URLSearchParams(location.search)
  const type = initial?.type ?? query.get('type')
  return <div className="lost-page">
    <main>
      {error || failure ? <div role="alert" className="lost-alert">{error || failure}
        <button onClick={error ? () => location.reload() : retry}>Thử lại</button>
      </div> : initial === undefined || !catalog ? <p role="status">Đang tải thông tin…</p>
        : type === 'FOUND' ? <FoundForm catalog={catalog} initial={initial} query={query} />
        : type === 'LOST' ? <LostForm catalog={catalog} initial={initial} />
        : <section className="found-choices">
          <h1>Đăng tin</h1>
          <p>Bạn muốn tìm lại đồ hay trao trả đồ vừa nhặt được?</p>
          <a href="/reports/new?type=FOUND">
            <HandHeart aria-hidden="true" /><span>Tôi nhặt được đồ<small>Giúp chủ đồ nhận lại qua bước xác minh.</small></span>
            <ArrowRight aria-hidden="true" />
          </a>
          <a href="/reports/new?type=LOST">
            <Search aria-hidden="true" /><span>Tôi bị mất đồ<small>Mô tả món đồ và nơi bạn nhìn thấy lần cuối.</small></span>
            <ArrowRight aria-hidden="true" />
          </a>
        </section>}
    </main>
  </div>
}

const examples: Record<string, [string, string, string]> = {
  DOCUMENTS_CARDS: ['Thẻ sinh viên tên An Nguyễn', 'Dấu hiệu trên bao thẻ', 'Đặc điểm mặt sau'],
  ELECTRONICS: ['Tai nghe trắng ở thư viện', 'Dấu vết trên vỏ', 'Phụ kiện đi kèm'],
  WALLET_MONEY: ['Ví da nâu tại sân trường', 'Vật bên trong', 'Đặc điểm ngăn ví'],
  KEYS: ['Chùm chìa khóa ở nhà xe', 'Số chìa khóa', 'Chi tiết móc khóa'],
  BAGS_BACKPACKS: ['Ba lô xanh ở phòng học', 'Vật trong túi phụ', 'Dấu hiệu trên quai'],
  CLOTHING_ACCESSORIES: ['Áo khoác ở sân thể thao', 'Kích cỡ', 'Chi tiết nhãn'],
  BOOKS_STATIONERY: ['Sổ tay bìa xanh ở căng tin', 'Ghi chú bên trong', 'Dấu hiệu trên bìa'],
  OTHER: ['Món đồ ở giảng đường', 'Dấu hiệu riêng', 'Chi tiết khó nhìn thấy'],
}

export function MaskedBadge({value}: {value?: string | null}) {
  return value && /^\*{2,}[0-9A-Za-z]{2,4}$/.test(value)
    ? <span className="found-mask">MSSV {value}</span> : null
}

type Props = { catalog: Catalog, initial: Report | null, query: URLSearchParams }

export function FoundForm({catalog, initial, query}: Props) {
  const [item, setItem] = useState(initial)
  const details = initial?.ownerDetails
  const [selection, setSelection] = useState({
    categoryCode: initial?.categoryCode ?? catalog.categories.find(c => c.code === query.get('categoryCode'))?.code ?? '',
    zoneCode: initial ? initial.zoneCode ?? '' : catalog.zones.find(z => z.code === query.get('zoneCode'))?.code ?? '',
  })
  const [files, setFiles] = useState<File[]>([])
  const [mask, setMask] = useState(initial?.maskedIdentifier ?? '')
  const [blur, setBlur] = useState(details?.blurPublicPhoto ?? true)
  const [second, setSecond] = useState(false)
  const [visited, setVisited] = useState(false)
  const [mode, setMode] = useState(initial?.handoverMode ?? '')
  const [note, setNote] = useState(details?.secretVerificationNote ?? '')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [busy, setBusy] = useState(false)
  const [closing, setClosing] = useState(false)
  const [now] = useState(() => Date.now())
  const heading = useRef<HTMLHeadingElement>(null)
  const timeAt = (ms: number) => vietnamTime(new Date(now + ms).toISOString())
  const category = catalog.categories.find(c => c.code === selection.categoryCode)
  const card = category?.code === 'DOCUMENTS_CARDS'
  const forced = category?.forceBlurFound ?? true
  const [example, ...prompts] = examples[selection.categoryCode] ?? examples.OTHER
  const hint = !item && query.get('hintLostReportId')
  const held = mode === 'HELD_BY_FINDER'
  const required = held && forced
  const path = item ? '/' + item.id : ''
  const preventUpload = !!item && !item?.ownerDetails?.blurPublicPhoto && (blur || forced)
  const locked = !!item && item.status !== 'OPEN'

  function step(next: boolean) {
    setError('')
    setNotice('')
    setSecond(next)
    if (next) setVisited(true)
    heading.current?.focus()
  }

  async function run(action: () => Promise<void>) {
    if (busy) return
    setError('')
    setNotice('')
    setBusy(true)
    try { await action() } catch (err) { setError(message(err)) } finally { setBusy(false) }
  }

  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy || locked) return
    const form = new FormData(event.currentTarget)
    if (!second) {
      if (!category) return setError('Hãy chọn danh mục đồ vật.')
      if (String(form.get('title')).trim().length < 5) return setError('Tiêu đề cần ít nhất 5 ký tự.')
      for (const key of ['title', 'publicDescription']) {
        if (/\p{Nd}{8}/u.test(String(form.get(key)))) return
      }
      return step(true)
    }
    if (!mode) return setError('Hãy chọn nơi giữ đồ.')
    if (!String(form.get(held ? 'finderContactInfo' : 'deskName') ?? '').trim())
      return setError(held ? 'Hãy nhập thông tin liên hệ.' : 'Hãy nhập tên quầy nhận đồ.')
    if (required && note.trim().length < 10) return setError('Ghi chú bí mật cần ít nhất 10 ký tự.')
    const date = String(form.get('occurredAt'))
    form.set('occurredAt', new Date(date + ':00+07:00').toISOString())
    form.set('categoryCode', selection.categoryCode)
    form.set('handoverMode', mode)
    if (selection.zoneCode) form.set('zoneCode', selection.zoneCode)
    if (card && mask) form.set('maskedIdentifier', mask)
    run(async () => {
      if (!item) {
        form.set('type', 'FOUND')
        form.set('blurPublicPhoto', String(forced || blur))
        if (hint) form.set('hintLostReportId', hint)
        files.forEach(file => form.append('images', file))
        const result = await reportRequest('', 'POST', form)
        location.replace('/reports/' + result.id + '/edit')
      } else {
        if (date === vietnamTime(item.occurredAt)) form.delete('occurredAt')
        const patch = {...Object.fromEntries(form), zoneCode: selection.zoneCode || null,
          maskedIdentifier: card && mask || null, blurPublicPhoto: forced || blur}
        setItem(await reportRequest(path, 'PATCH', patch))
        step(false)
        setNotice('Đã lưu thay đổi.')
      }
    })
  }

  return <form className="found" onSubmit={save}>
    <h1 ref={heading} tabIndex={-1}>{item ? 'Quản lý tin nhặt được' : 'Báo nhặt được đồ'}</h1>
    {item && <p className="lost-intro">{item.caseCode} · {item.title}</p>}
    {hint && <NoticeBanner tone="indigo">Tin này sẽ được gửi đến người báo mất để họ xem và xác minh.</NoticeBanner>}
    {locked ? <NoticeBanner tone="ochre">Tin đã khóa chỉnh sửa. Bạn có thể xem lại thông tin đã gửi.</NoticeBanner> :
      <ol className="found-progress">
        <li aria-current={!second ? 'step' : undefined}>1. Thông tin món đồ</li>
        <li aria-current={second ? 'step' : undefined}>2. Lưu giữ và xác minh</li>
      </ol>}
    {notice && <NoticeBanner tone="teal">{notice}</NoticeBanner>}
    <fieldset className="found-step" disabled={locked} hidden={second && !locked}>
      <div className="lost-grid">
        <div className="lost-column">
          <CatalogFields only="category" catalog={catalog} value={selection} onChange={next => {
            if (next.categoryCode !== selection.categoryCode) setBlur(true)
            setSelection(next)
          }} />
          <div className="lost-field">
            <strong>2. Ảnh chụp ({(item?.images.length ?? 0) + files.length}/3)</strong>
            <small>JPEG, PNG hoặc WebP. {item && !locked && 'Thay đổi ảnh được lưu ngay.'}</small>
            <PhotoPicker {...{item, files, setFiles, setItem, busy, run, setNotice, preventUpload}} />
            {preventUpload && <small>Hãy lưu chế độ che mờ trước khi thêm ảnh mới.</small>}
            <label className="lost-checkbox">
              <input type="checkbox" disabled={forced} checked={forced || blur} onChange={e => setBlur(e.target.checked)} />
              Che mờ ảnh công khai {forced && category && <Lock size={16} aria-hidden="true" />}
            </label>
            <small>{!category ? 'Chọn danh mục để xem chế độ che mờ.' : forced
              ? 'Bắt buộc với nhóm này. Chỉ bạn và kiểm duyệt viên xem được ảnh gốc.'
              : blur ? 'Ảnh được che mờ để tránh người khác nhận nhầm.'
                : 'Mọi người sẽ thấy ảnh rõ. Kiểm tra kỹ trước khi lưu.'}</small>
            {!item && <VisionConsent category={category} photo={files[0]} blurred={blur || forced} />}
          </div>
        </div>
        <div className="lost-column">
          <ReportTitle category={selection.categoryCode} initial={initial?.title} example={example} />
          {card && <div className="lost-field">
            <label htmlFor="mask">Mã đã che</label>
            <input id="mask" value={mask} maxLength={40} pattern="\*{2,}[0-9A-Za-z]{2,4}"
              placeholder="***044" onChange={e => setMask(e.target.value)} />
            <small>Không bắt buộc. Nhập ít nhất hai dấu * và 2–4 ký tự cuối.</small>
            <MaskedBadge value={mask} />
          </div>}
          <PiiGuardTextarea initial={initial?.publicDescription ?? ''} found />
          <div className="lost-field">
            <label htmlFor="when">Thời điểm nhặt được</label>
            <input id="when" type="datetime-local" required name="occurredAt" defaultValue={initial ? vietnamTime(initial.occurredAt) : timeAt(0)}
              min={initial ? undefined : timeAt(-365 * 86400000)} max={timeAt(900000)} />
            <small>Theo giờ Việt Nam.</small>
          </div>
          <CatalogFields only="zone" catalog={catalog} value={selection} onChange={setSelection} allowUnknown />
        </div>
      </div>
    </fieldset>
    {(visited || locked) && <fieldset className="found-step" hidden={!second && !locked} disabled={!second || locked}>
      <div className="lost-grid">
        <div className="lost-column">
          <h2>Nơi giữ đồ</h2>
          <div className="found-mode">
            <button type="button" aria-pressed={mode === 'DROPPED_AT_DESK'} onClick={() => setMode('DROPPED_AT_DESK')}>
              <Building2 size={20} aria-hidden="true" />Đã gửi tại quầy
            </button>
            <button type="button" aria-pressed={held} onClick={() => setMode('HELD_BY_FINDER')}>
              <UserRound size={20} aria-hidden="true" />Tôi đang giữ
            </button>
          </div>
          {held && <>
            <div className="lost-field">
              <label htmlFor="contact">Thông tin liên hệ</label>
              <input id="contact" required name="finderContactInfo" maxLength={160} defaultValue={details?.finderContactInfo ?? ''} />
              <small>Chỉ chia sẻ với người được duyệt nhận đồ và kiểm duyệt viên.</small>
            </div>
            <div className="lost-field">
              <label htmlFor="meeting">Gợi ý điểm hẹn (không bắt buộc)</label>
              <input id="meeting" name="preferredMeetupNote" maxLength={200} defaultValue={details?.preferredMeetupNote ?? ''} />
            </div>
          </>}
          {mode === 'DROPPED_AT_DESK' && <>
            <div className="lost-field">
              <label htmlFor="desk">Tên quầy</label>
              <input required name="deskName" id="desk" maxLength={120} placeholder="Ví dụ, quầy trực thư viện"
                defaultValue={details?.deskName ?? ''} />
              <small>Người nhận chỉ biết tên quầy sau khi được duyệt.</small>
            </div>
            <div className="lost-field">
              <label htmlFor="locker">Số tủ hoặc ngăn (không bắt buộc)</label>
              <input id="locker" name="deskLockerDetail" maxLength={120} defaultValue={details?.deskLockerDetail ?? ''} />
              <small>Chỉ bạn và kiểm duyệt viên thấy thông tin này.</small>
            </div>
          </>}
        </div>
        <div className="lost-column">
          <h2><Lock aria-hidden="true" size={18} /> Két xác minh</h2>
          <NoticeBanner tone="ochre">Giữ lại một chi tiết chỉ chủ đồ biết. Kiểm duyệt viên sẽ dùng để đối chiếu.</NoticeBanner>
          <div className="lost-field">
            <label htmlFor="secret">Ghi chú bí mật</label>
            <textarea name="secretVerificationNote" id="secret" value={note} rows={5}
              onChange={e => setNote(e.target.value)} required={required} minLength={required ? 10 : undefined} maxLength={1000} />
            <small>{required ? 'Bắt buộc, ít nhất 10 ký tự.' : 'Không bắt buộc.'} Không hiển thị trên bảng tin.</small>
          </div>
          <div className="found-prompts">
            {prompts.map(prompt => <button type="button" key={prompt}
              disabled={note.length + prompt.length + 3 > 1000}
              onClick={() => {
                setNote(note + (note ? '\n' : '') + prompt + ' – ')
                document.getElementById('secret')?.focus()
              }}>{prompt}</button>)}
          </div>
        </div>
      </div>
    </fieldset>}
    {error && !closing && <NoticeBanner tone="rust">{error}</NoticeBanner>}
    {!locked && <div className="lost-actions">
      {second && <button type="button" disabled={busy} onClick={() => step(false)}>Quay lại</button>}
      <button className="lost-save" type="submit" disabled={busy || closing}>
        {busy ? 'Đang xử lý…' : !second ? 'Tiếp tục' : item ? 'Lưu thay đổi' : 'Đăng tin nhặt được'}
        {!busy && (second ? <ShieldCheck size={16} aria-hidden="true" /> : <ArrowRight size={16} aria-hidden="true" />)}
      </button>
      {!second && item && <button type="button" disabled={busy} onClick={() => { setError(''); setClosing(true) }}>Đóng tin</button>}
    </div>}
    {locked && <div className="lost-result"><a href="/">Về bảng tin</a></div>}
    {closing && <AccessibleDialog title="Đóng tin nhặt được" onDismiss={() => setClosing(false)}>
      <div className="lost-confirm">
        <p>Tin sẽ ẩn khỏi bảng tin và không thể sửa tiếp.</p>
        {error && <NoticeBanner tone="rust">{error}</NoticeBanner>}
        <button type="button" disabled={busy} onClick={() => setClosing(false)}>Quay lại</button>
        <button type="button" disabled={busy} onClick={() => run(async () => {
          setItem(await reportRequest(path + '/close', 'POST', {resolution:'CLOSED'}))
          setClosing(false)
          location.reload()
        })}>Xác nhận</button>
      </div>
    </AccessibleDialog>}
  </form>
}
