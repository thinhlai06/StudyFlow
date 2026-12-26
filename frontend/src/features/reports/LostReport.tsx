import { useEffect, useState, type FormEvent } from 'react'
import { Check, ImagePlus, LockKeyhole, X } from 'lucide-react'
import { AccessibleDialog, BlurredPrivacyImage, NoticeBanner } from '../../shared/components'
import { CatalogFields, useCatalog, type Catalog } from './CatalogFields'
import { compressPhoto, reportRequest, vietnamTime, type Lost } from './reportClient'
import './lost.css'

export function ReportTitle({ category, initial = '' }: { category: string, initial?: string }) {
  const [title, setTitle] = useState(initial)
  const warn = category === 'DOCUMENTS_CARDS' && /[0-9]{8,12}/.test(title)
  return <div className="lost-field">
    <label htmlFor="title">Tiêu đề</label>
    <input id="title" name="title" required minLength={5} maxLength={160} value={title}
      onChange={e => setTitle(e.target.value)} aria-describedby={warn ? 'title-alert' : undefined}
      placeholder="Ví dụ, ba lô xanh để quên ở thư viện" />
    {warn && <small id="title-alert" role="alert" className="lost-alert">
      Hãy che mã số trong tiêu đề công khai, chỉ giữ lại vài số cuối.
    </small>}
  </div>
}

export function PiiGuardTextarea({ initial }: { initial: string }) {
  const [text, setText] = useState(initial)
  const [confirmed, setConfirmed] = useState(false)
  const sensitive = /[0-9]{8,12}|\b(mssv|cccd|cmnd|stk)\b/i.test(text)
  return <div className="lost-field">
    <label htmlFor="public-description">Mô tả công khai</label>
    <textarea name="publicDescription" id="public-description" rows={4} maxLength={2000}
      placeholder="Màu sắc, hình dáng, nơi bạn có thể đã để quên…" value={text}
      onChange={e => { setText(e.target.value); setConfirmed(false) }} />
    {sensitive && <NoticeBanner tone="rust">
      <div>Nội dung có thể chứa thông tin cá nhân. Hãy xóa số điện thoại, mã sinh viên hoặc số tài khoản.
        <label className="lost-checkbox">
          <input required type="checkbox" checked={confirmed} onChange={e => setConfirmed(e.target.checked)} />
          Tôi xác nhận đây là thông tin có thể công khai
        </label>
      </div>
    </NoticeBanner>}
  </div>
}

const message = (err: unknown) => err instanceof Error && !(err instanceof TypeError)
  ? err.message : 'Chưa kết nối được máy chủ. Vui lòng thử lại.'

export function LostReport({ id }: { id?: string }) {
  const { catalog, failure, retry } = useCatalog()
  const [initial, setInitial] = useState<Lost | null>()
  const [error, setError] = useState('')
  useEffect(() => {
    let active = true
    async function load() {
      const item = id ? await reportRequest('/' + id) : null
      if (item && (!item.isOwner || item.type !== 'LOST')) throw new Error('Bạn không thể sửa tin này.')
      if (active) setInitial(item)
    }
    load().catch(err => { if (active) setError(message(err)) })
    return () => { active = false }
  }, [id])
  return <div className="lost-page">
    <main>
      {error || failure ? <div role="alert" className="lost-alert">{error || failure}
        <button onClick={error ? () => location.reload() : retry}>Thử lại</button>
      </div> : initial === undefined || !catalog ? <p role="status">Đang tải thông tin…</p>
        : <LostForm catalog={catalog} initial={initial} />}
    </main>
  </div>
}

function LocalPreview({ file }: { file: File }) {
  const [url, setUrl] = useState('')
  useEffect(() => {
    const path = URL.createObjectURL(file)
    setUrl(path)
    return () => URL.revokeObjectURL(path)
  }, [file])
  return url ? <img src={url} alt="Ảnh chờ đăng" /> : null
}

function LostForm({ catalog, initial }: { catalog: Catalog, initial: Lost | null }) {
  const [item, setItem] = useState(initial)
  const [selection, setSelection] = useState({
    categoryCode: initial?.categoryCode ?? '', zoneCode: initial?.zoneCode ?? '',
  })
  const [files, setFiles] = useState<File[]>([])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [resolution, setResolution] = useState('')
  const [now] = useState(() => Date.now())
  const timeAt = (ms: number) => vietnamTime(new Date(now + ms).toISOString())
  const existing = item?.images ?? []
  const count = existing.length + files.length
  const path = item ? '/' + item.id : ''
  const locked = item && item.status !== 'OPEN'

  async function run(action: () => Promise<void>) {
    if (busy) return
    setError('')
    setNotice('')
    setBusy(true)
    try { await action() } catch (err) { setError(message(err)) } finally { setBusy(false) }
  }

  function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    if (!selection.categoryCode) return setError('Bạn hãy chọn danh mục đồ vật.')
    const date = String(form.get('occurredAt'))
    form.set('occurredAt', new Date(date + ':00+07:00').toISOString())
    form.set('categoryCode', selection.categoryCode)
    if (selection.zoneCode) form.set('zoneCode', selection.zoneCode)
    run(async () => {
      if (!item) {
        form.set('type', 'LOST')
        files.forEach(file => form.append('images', file))
        const created = await reportRequest('', 'POST', form)
        location.replace('/reports/' + created.id + '/edit')
      } else {
        if (date === vietnamTime(item.occurredAt)) form.delete('occurredAt')
        const patch = { ...Object.fromEntries(form), zoneCode: selection.zoneCode || null }
        setItem(await reportRequest(path, 'PATCH', patch))
        setNotice('Đã lưu thay đổi.')
      }
    })
  }

  function addPhotos(chosen: File[]) {
    run(async () => {
      if (count + chosen.length > 3) throw new Error('Mỗi tin có tối đa 3 ảnh.')
      const ready: File[] = []
      for (const file of chosen) ready.push(await compressPhoto(file))
      if (item) {
        const data = new FormData()
        ready.forEach(file => data.append('images', file))
        setItem(await reportRequest(path + '/images', 'POST', data))
        setNotice('Đã thêm ảnh.')
      } else setFiles([...files, ...ready])
    })
  }

  if (locked) return <section className="lost-result">
    <Check size={32} aria-hidden="true" />
    <h1>{item.status === 'RESOLVED' ? 'Đã tìm thấy đồ' : 'Tin đã ngừng hiển thị'}</h1>
    <p>{item.caseCode} · {item.title}</p><a href="/">Về bảng tin</a>
  </section>

  return <form onSubmit={save}>
    <h1>{item ? 'Quản lý tin báo mất' : 'Báo mất đồ'}</h1>
    <p className="lost-intro">{item ? item.caseCode + ' · Đang tìm kiếm' :
      'Mô tả món đồ để người nhặt dễ nhận ra. Giữ lại một đặc điểm riêng để xác minh.'}</p>
    <CatalogFields catalog={catalog} value={selection} onChange={setSelection} allowUnknown />
    <div className="lost-grid">
      <div className="lost-column">
        <ReportTitle category={selection.categoryCode} initial={item?.title} />
        <div className="lost-field">
          <label htmlFor="occurred">Thời điểm mất đồ</label>
          <input id="occurred" type="datetime-local" name="occurredAt" required
            defaultValue={initial ? vietnamTime(initial.occurredAt) : timeAt(0)}
            min={initial ? undefined : timeAt(-365 * 86400000)} max={timeAt(900000)} />
          <small>Chọn lúc gần nhất bạn còn thấy đồ, theo giờ Việt Nam.</small>
        </div>
        <PiiGuardTextarea initial={initial?.publicDescription ?? ''} />
      </div>
      <div className="lost-column">
        <div className="lost-field">
          <label htmlFor="proof"><LockKeyhole size={16} aria-hidden="true" /> Ghi chú chứng minh riêng</label>
          <NoticeBanner tone="indigo">Chỉ bạn xem được phần này. Ghi lại dấu hiệu riêng như vết xước hoặc vật bên trong túi.</NoticeBanner>
          <textarea id="proof" name="privateProofNote" rows={4} maxLength={1000}
            defaultValue={initial?.ownerDetails?.privateProofNote ?? ''} />
        </div>
        <div className="lost-field">
          <strong>Ảnh công khai ({count}/3)</strong>
          <small>JPEG, PNG hoặc WebP. Tránh chụp thông tin cá nhân.{item && ' Thay đổi ảnh được lưu ngay.'}</small>
          <div className="lost-images">
            {existing.map((p,i) => <div key={p.id}>
              <BlurredPrivacyImage previewUrl={p.previewUrl} isBlurred={false} alt={'Ảnh ' + (i + 1)}
                renew={async () => (await reportRequest(path)).images.find(img => img.id === p.id)?.previewUrl ?? ''} />
              <button type="button" disabled={busy} aria-label={'Xóa ảnh ' + (i + 1)}
                onClick={() => run(async () => {
                  setItem(await reportRequest(path + '/images/' + p.id, 'DELETE'))
                  setNotice('Đã xóa ảnh.')
                })}><X size={18} /></button>
            </div>)}
            {files.map((f,i) => <div key={i}>
              <LocalPreview file={f} />
              <button type="button" disabled={busy} aria-label={'Bỏ ảnh ' + (i + 1)}
                onClick={() => setFiles(files.filter(file => f !== file))}><X size={18} /></button>
            </div>)}
            {count < 3 && <label className="lost-add">
              <ImagePlus size={22} aria-hidden="true" />Thêm ảnh
              <input type="file" multiple disabled={busy} accept="image/jpeg,image/png,image/webp"
                onChange={e => {
                  if (e.target.files?.length) addPhotos(Array.from(e.target.files))
                  e.target.value = ''
                }} />
            </label>}
          </div>
        </div>
      </div>
    </div>
    {error && !resolution && <p className="lost-alert" role="alert">{error}</p>}
    {notice && <p role="status">{notice}</p>}
    <div className="lost-actions">
      <button className="lost-save" disabled={busy || !!resolution} type="submit">
        {busy ? 'Đang xử lý…' : item ? 'Lưu thay đổi' : 'Đăng tin báo mất'}
      </button>
      {item && !resolution && <>
        <button type="button" disabled={busy} onClick={() => setResolution('RESOLVED')}>Tôi đã tìm thấy đồ rồi</button>
        <button type="button" disabled={busy} onClick={() => setResolution('CLOSED')}>Đóng tin</button>
      </>}
    </div>
    {resolution && <AccessibleDialog title="Xác nhận thay đổi" onDismiss={() => setResolution('')}>
      <div className="lost-confirm">
      {error && <NoticeBanner tone="rust">{error}</NoticeBanner>}
      <p>{resolution === 'RESOLVED' ? 'Xác nhận đã tìm thấy đồ?' : 'Đóng và ẩn tin khỏi bảng tin?'} Bạn sẽ không thể sửa tin này nữa.</p>
      <button type="button" disabled={busy} onClick={() => setResolution('')}>Quay lại</button>
      <button type="button" disabled={busy} onClick={() => run(async () =>
        setItem(await reportRequest(path + '/close', 'POST', { resolution })))}>Xác nhận</button>
    </div></AccessibleDialog>}
  </form>
}
