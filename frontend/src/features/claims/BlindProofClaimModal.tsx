import { useEffect, useId, useRef, useState } from 'react'
import { ImagePlus, LockKeyhole, Send, ShieldCheck, X } from 'lucide-react'
import { apiClient } from '../../shared/apiClient'
import { AccessibleDialog, BlurredPrivacyImage, NoticeBanner } from '../../shared/components'
import { StatusLabelMap } from '../../shared/StatusLabelMap'
import { activeReports } from '../matching/Matches'
import type { Card } from '../reports/PublicFeed'
import { compressPhoto, type Detail } from '../reports/reportClient'
import { PickupSlipBand, type PickupSlip } from './PickupSlipBand'
import './claims.css'

export type Claim = {
  id: string, status: keyof typeof StatusLabelMap.claim, foundReport: Card,
  proofText: string, moderatorNote: string | null, evidencePhotos: {id: string}[]
  isHandoverLocked: boolean, pickupSlip: PickupSlip | null
}
type Change = (next: Claim) => void
const uuid = /^[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}$/i
const hints: Record<string,string[]> = {
  ELECTRONICS: ['Vết xước', 'Ốp bảo vệ', 'Tên Bluetooth'],
  WALLET_MONEY: ['Ngăn bên trong', 'Màu lớp lót', 'Vật đi kèm'],
  DOCUMENTS_CARDS: ['Bao thẻ', 'Dây đeo', 'Dấu gấp'],
  KEYS: ['Số chìa', 'Móc khóa', 'Chữ khắc'],
  BAGS_BACKPACKS: ['Ngăn phụ', 'Vật bên trong', 'Dấu sờn'],
  BOOKS_STATIONERY: ['Ghi chú', 'Dấu trang', 'Bìa bọc'],
  CLOTHING_ACCESSORIES: ['Nhãn may', 'Kích cỡ', 'Đường chỉ'],
  OTHER: ['Dấu riêng', 'Vật đi kèm', 'Chỗ đã sửa'],
}

class ClaimError extends Error {}
class ClaimLimit extends ClaimError {
  readonly seconds: number | null
  constructor(seconds: number | null) {
    super(seconds === null ? 'Bạn đã gửi đủ 3 yêu cầu cho món đồ này.' : 'Bạn cần chờ 15 phút giữa hai lần gửi yêu cầu cho cùng một món đồ.')
    this.seconds = seconds
  }
}

function waitLabel(seconds: number) {
  if (seconds < 60) return seconds + ' giây'
  return Math.floor(seconds / 60) + ' phút ' + String(seconds % 60).padStart(2, '0') + ' giây'
}
const errorMessage = (e: unknown) => e instanceof ClaimError ? e.message : 'Chưa thể kết nối. Vui lòng thử lại.'

async function request(path: string, method = 'GET', body?: FormData): Promise<Claim> {
  const response = await apiClient('/api/v1/' + path, {method, body, cache:'no-store'})
  if (response.ok) return response.json()
  const seconds = Number(response.headers.get('Retry-After'))
  const errors: Record<number,string> = {
    400: 'Hãy kiểm tra độ dài mô tả và ảnh. Mỗi hồ sơ có tối đa 2 ảnh, mỗi ảnh tối đa 5 MB.',
    403: 'Bạn không có quyền thực hiện thao tác này.',
    404: 'Không tìm thấy tin hoặc yêu cầu này.',
    409: 'Tin hoặc yêu cầu đã thay đổi. Hãy kiểm tra lại trước khi gửi.',
    429: 'Bạn đã đạt giới hạn tải ảnh.' + (seconds > 0 ? ' Thử lại sau ' + seconds + ' giây.' : ''),
  }
  const problem = await response.json().catch(() => null)
  if (response.status === 429 && problem?.code === 'CLAIM_MAX_ATTEMPTS_REACHED') throw new ClaimLimit(null)
  if (response.status === 429 && problem?.code === 'CLAIM_COOLDOWN_ACTIVE') {
    throw new ClaimLimit(Number.isInteger(seconds) && seconds > 0 && seconds <= 900 ? seconds : 0)
  }
  if (problem?.code === 'ACTIVE_CLAIM') throw new ClaimError('Bạn đã gửi yêu cầu cho món này và đang chờ xử lý.')
  if (problem?.code === 'INACTIVE_LOST') throw new ClaimError('Tin báo mất đã đóng. Hãy đổi hoặc bỏ liên kết.')
  throw new ClaimError(errors[response.status] ?? 'Chưa thể xử lý yêu cầu. Vui lòng thử lại.')
}

function Thumbnail({file, index, remove, busy}: {file: File, index: number, remove: () => void, busy: boolean}) {
  const ref = useRef<HTMLImageElement>(null)
  useEffect(() => {
    const url = URL.createObjectURL(file)
    ref.current!.src = url
    return () => URL.revokeObjectURL(url)
  }, [file])
  return <div className="proof-thumb">
    <img ref={ref} alt={'Ảnh đã chọn ' + (index+1)} />
    <button type="button" aria-label={'Xóa ảnh ' + (index+1)} disabled={busy} onClick={remove}>
      <X size={18} aria-hidden="true" />
    </button>
  </div>
}

function EvidenceForm({item, linked, claim, busy, setBusy, onChange}: {
  item: Pick<Card, 'id' | 'categoryCode'>, linked?: string, claim?: Claim, busy: boolean, setBusy: (busy: boolean) => void, onChange: Change
}) {
  const field = useId()
  const [choices, setChoices] = useState<Card[]>()
  const [lost, setLost] = useState(linked ?? '')
  const [loadFailed, setLoadFailed] = useState(false)
  const [proof, setProof] = useState('')
  const [files, setFiles] = useState<File[]>([])
  const [error, setError] = useState('')
  const [limit, setLimit] = useState<ClaimLimit>()
  const [remaining, setRemaining] = useState(0)
  useEffect(() => {
    if (!limit?.seconds) return
    const until = Date.now() + limit.seconds * 1000
    function tick() {
      const left = Math.max(0, Math.ceil((until - Date.now()) / 1000))
      setRemaining(left)
      if (!left) setLimit(undefined)
    }
    const interval = window.setInterval(tick, 1000)
    document.addEventListener('visibilitychange', tick)
    return () => {
      window.clearInterval(interval)
      document.removeEventListener('visibilitychange', tick)
    }
  }, [limit])
  const minimum = claim ? 10 : 15
  const count = [...proof.trim()].length
  const level = count < 30 ? 0 : count < 90 ? 1 : 2
  const used = files.length + (claim?.evidencePhotos.length ?? 0)
  const invalidLink = !!lost && !choices?.some(r => r.id === lost)
  useEffect(() => {
    if (claim) return
    let live = true
    activeReports().then(items => {
      if (live) setChoices(items.filter(r => r.type === 'LOST' && r.status === 'OPEN'))
    }).catch(() => { if (live) { setChoices([]); setLoadFailed(true) } })
    return () => { live = false }
  }, [claim])

  async function selectImages(input: HTMLInputElement) {
    const selection = [...(input.files ?? [])]
    input.value = ''
    if (busy || !selection.length) return
    if (used + selection.length > 2) return setError('Mỗi hồ sơ có tối đa 2 ảnh, kể cả ảnh đã gửi.')
    setBusy(true)
    setError('')
    try {
      const compressed = []
      for (const file of selection) compressed.push(await compressPhoto(file))
      setFiles([...files,...compressed])
    } catch { setError('Không đọc được ảnh. Hãy chọn ảnh JPEG, PNG hoặc WebP khác.') }
    finally { setBusy(false) }
  }

  const blocked = busy || limit?.seconds === null || remaining > 0 || count < minimum || count > 2000 || invalidLink
  async function submit() {
    if (blocked) return
    setBusy(true)
    setError('')
    const body = new FormData()
    body.set(claim ? 'additionalProof' : 'proofText', proof.trim())
    if (!claim && lost) body.set('lostReportId',lost)
    for (const file of files) body.append('evidenceImages',file)
    const path = claim ? 'claims/' + claim.id + '/supplement' : 'reports/' + item.id + '/claims'
    try { onChange(await request(path,'POST',body)) }
    catch (e) {
      if (e instanceof ClaimLimit && e.seconds !== 0) {
        setLimit(e)
        setRemaining(e.seconds ?? 0)
      } else setError(errorMessage(e))
    }
    finally { setBusy(false) }
  }

  return <form className="proof-form" onSubmit={e => { e.preventDefault(); void submit() }}>
    {!claim && <>
      <div className="proof-privacy"><LockKeyhole size={18} aria-hidden="true" />
        Chỉ bạn và kiểm duyệt viên được xem bằng chứng. Hãy che số thẻ và thông tin liên hệ trên ảnh.
      </div>
      {(!!linked || !!choices?.length) && <div>
        <label htmlFor="proof-link">Tin báo mất của bạn <span>(nếu có)</span></label>
        <select id="proof-link" disabled={busy || !choices} value={lost} onChange={e => setLost(e.target.value)}>
          <option value="">Không liên kết</option>
          {invalidLink && <option value={lost} disabled>{choices ? 'Tin không khả dụng' : 'Đang kiểm tra tin…'}</option>}
          {choices?.map(r => <option key={r.id} value={r.id}>{r.caseCode} · {r.title}</option>)}
        </select>
        {lost && <a className="proof-link" href={'/reports/' + lost} target="_blank" rel="noreferrer">Xem tin báo mất liên kết</a>}
      </div>}
      {(loadFailed || (choices && invalidLink)) && <NoticeBanner tone="ochre">
        Chưa thể liên kết tin mất. Bạn có thể tải lại trang hoặc chọn gửi không liên kết.
      </NoticeBanner>}
    </>}
    <div>
      <label htmlFor={field}>{claim ? 'Bằng chứng bổ sung' : 'Đặc điểm chỉ bạn biết'}</label>
      <div className="proof-hints" id={field+'-hints'}>{(hints[item.categoryCode] ?? hints.OTHER).map(h =>
        <span key={h}>{h}</span>)}</div>
      <textarea id={field} value={proof} disabled={busy} rows={4} required maxLength={2000}
        aria-describedby={field+'-hints '+field+'-count'} placeholder={claim ? 'Trả lời câu hỏi của kiểm duyệt viên…' : 'Mô tả một dấu hiệu giúp đối chiếu với món đồ…'}
        onChange={e => setProof(e.target.value)} />
      <div className="proof-count" id={field+'-count'}>
        <span aria-live="polite">{['Cần chi tiết hơn','Khá rõ ràng','Chi tiết dễ đối chiếu'][level]}</span>
        <span>{count < minimum ? 'Tối thiểu ' + minimum + ' ký tự' : count + ' / 2000'}</span>
      </div>
    </div>
    <div className="proof-files">
      {files.map((file,index) => <Thumbnail key={index} file={file} index={index} busy={busy}
        remove={() => { setFiles(files.filter(f => f !== file)); setError('') }} />)}
      {used < 2 ? <label className="proof-add"><ImagePlus size={18} aria-hidden="true" />Thêm ảnh ({used}/2)
        <input type="file" accept="image/jpeg,image/png,image/webp" multiple disabled={busy}
          onChange={e => void selectImages(e.currentTarget)} />
      </label> : <span>Đã đủ 2 ảnh</span>}
    </div>
    {error && <NoticeBanner tone="rust">{error}</NoticeBanner>}
    {limit && <NoticeBanner tone="rust">
      {limit.seconds === null ? limit.message : <>
        Bạn có thể gửi lại sau <strong role="timer" aria-live="off">{waitLabel(remaining)}</strong>.
      </>}
    </NoticeBanner>}
    <button className="cf-action" disabled={blocked} type="submit">
      <Send size={16} aria-hidden="true" />{busy ? 'Đang xử lý…' : claim ? 'Gửi bổ sung' : 'Gửi yêu cầu nhận đồ'}
    </button>
  </form>
}

async function evidenceUrl(path: string): Promise<string> {
  const response = await apiClient(path,{cache:'no-store'})
  if (!response.ok) throw new Error()
  return (await response.json()).url
}

function EvidenceImage({claimId, imageId, index}: {claimId: string, imageId: string, index: number}) {
  const [url, setUrl] = useState('')
  const [failed, setFailed] = useState(false)
  const [attempt, setAttempt] = useState(0)
  const path = '/api/v1/claims/' + claimId + '/evidence/' + imageId + '/url'
  useEffect(() => {
    let live = true
    evidenceUrl(path).then(value => { if (live) setUrl(value) })
      .catch(() => { if (live) setFailed(true) })
    return () => { live = false }
  }, [path,attempt])
  if (failed) return <button className="proof-link" onClick={() => { setFailed(false); setAttempt(attempt+1) }}>Tải lại ảnh {index+1}</button>
  if (!url) return <span role="status">Đang tải ảnh…</span>
  return <BlurredPrivacyImage previewUrl={url} alt={'Bằng chứng số ' + (index+1)} isBlurred={false} renew={() => evidenceUrl(path)} />
}

export function Submitted({item, claim, onChange, inline=false}: {
  item: Pick<Card, 'id' | 'categoryCode'>, claim: Claim, onChange: Change, inline?: boolean
}) {
  const [confirm, setConfirm] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  async function withdraw() {
    if (busy) return
    setBusy(true)
    setError('')
    try {
      onChange(await request('claims/' + claim.id + '/withdraw','POST'))
      setConfirm(false)
    } catch (e) { setError(errorMessage(e)) }
    finally { setBusy(false) }
  }

  return <section className="proof-record" aria-label="Yêu cầu của bạn">
    {!inline && <h2 tabIndex={-1}><LockKeyhole size={16} aria-hidden="true" />Yêu cầu của bạn</h2>}
    <strong role="status">{StatusLabelMap.claim[claim.status]}</strong>
    {!inline && claim.status === 'APPROVED' && claim.pickupSlip &&
      <PickupSlipBand slip={claim.pickupSlip} locked={claim.isHandoverLocked} />}
    {inline && claim.moderatorNote && ['REJECTED','REVOKED'].includes(claim.status) &&
      <NoticeBanner tone="rust">{claim.moderatorNote}</NoticeBanner>}
    {!inline && <p className="proof-sent">{claim.proofText}</p>}
    {!inline && !!claim.evidencePhotos.length && <div className="proof-saved">
      {claim.evidencePhotos.map((image,index) => <EvidenceImage key={image.id} claimId={claim.id} imageId={image.id} index={index} />)}
    </div>}
    {claim.status === 'NEED_MORE_INFO' && <>
      <NoticeBanner tone="ochre"><strong>Kiểm duyệt viên hỏi</strong><p>{claim.moderatorNote}</p></NoticeBanner>
      <EvidenceForm item={item} claim={claim} busy={busy} setBusy={setBusy} onChange={onChange} />
    </>}
    {['PENDING','NEED_MORE_INFO','ON_HOLD'].includes(claim.status) &&
      <button className="proof-link proof-withdraw" disabled={busy} onClick={() => setConfirm(true)}>Rút yêu cầu</button>}
    {confirm && <AccessibleDialog title="Rút yêu cầu nhận đồ?" onDismiss={() => { if (!busy) { setConfirm(false); setError('') } }}>
      <p>Kiểm duyệt viên sẽ ngừng xét hồ sơ này. Bạn không thể hoàn tác sau khi rút.</p>
      {error && <NoticeBanner tone="rust">{error}</NoticeBanner>}
      <div className="proof-files">
        <button className="proof-link" disabled={busy} onClick={() => { setConfirm(false); setError('') }}>Giữ yêu cầu</button>
        <button className="cf-action proof-danger" disabled={busy} onClick={withdraw}>Xác nhận rút</button>
      </div>
    </AccessibleDialog>}
  </section>
}

export function BlindProofClaimModal({item, onStatus}: {item: Detail, onStatus: (status: Card['status']) => void}) {
  const query = new URLSearchParams(location.search)
  const lost = query.get('lostReportId') ?? ''
  const linked = query.get('foundReportId') === item.id && lost !== item.id && uuid.test(lost) ? lost : ''
  const [initial] = useState(() => query.get('claimId'))
  const [open, setOpen] = useState(Boolean(linked && !initial))
  const [claim, setClaim] = useState<Claim>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  useEffect(() => {
    if (!initial) return
    let live = true
    async function load() {
      if (!uuid.test(initial!)) throw new ClaimError('Liên kết yêu cầu không hợp lệ.')
      const result = await request('claims/' + initial)
      if (result.foundReport.id !== item.id || result.id !== initial) throw new ClaimError('Yêu cầu không thuộc tin này.')
      if (live) setClaim(result)
    }
    load().catch(e => { if (live) setError(errorMessage(e)) })
    return () => { live = false }
  }, [initial,item.id])

  function update(next: Claim) {
    setOpen(false)
    setClaim(next)
    onStatus(next.foundReport.status)
    history.replaceState(null,'','/reports/' + item.id + '?claimId=' + next.id)
    requestAnimationFrame(() => document.querySelector<HTMLElement>('.proof-record h2')?.focus())
  }

  if (error) return <NoticeBanner tone="rust">{error} <a href={'/reports/' + item.id}>Quay lại tin</a></NoticeBanner>
  if (initial && !claim) return <p role="status">Đang tải yêu cầu…</p>
  const canSend = item.canSubmitClaim && ['OPEN','UNDER_VERIFICATION'].includes(item.status)
  return <>
    {claim && <Submitted item={item} claim={claim} onChange={update} />}
    {canSend && (!claim || ['WITHDRAWN','REJECTED','REVOKED','AUTO_CLOSED','CANCELLED'].includes(claim.status)) && <>
      <button className="cf-action" onClick={() => setOpen(true)}>
        <ShieldCheck size={18} aria-hidden="true" />Gửi xác minh</button>
      {open && <AccessibleDialog title="Xác minh quyền sở hữu" onDismiss={() => { if (!busy) setOpen(false) }}>
        <EvidenceForm item={item} linked={linked} busy={busy} setBusy={setBusy} onChange={update} />
      </AccessibleDialog>}
    </>}
  </>
}
