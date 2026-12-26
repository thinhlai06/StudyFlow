import { useEffect, useState, type FormEvent } from 'react'
import { CheckCheck, Clock3, Handshake } from 'lucide-react'
import { apiClient } from '../../shared/apiClient'
import { ChainOfCustodyStrip, NoticeBanner } from '../../shared/components'
import { vietnamTime } from '../reports/reportClient'
import './handover.css'

export type Exchange = {
  claimId: string, handoverExpiresAt: string, handoverAttempts: number,
  maxHandoverAttempts: number, isHandoverLocked: boolean
}
export type FinderItem = Exchange & {
  foundReportId: string, foundCaseCode: string, foundTitle: string, claimantDisplayName: string
}

export function HandoverForm({item, desk, done, onAttempts}: {
  item: Exchange, desk: boolean, done: () => void, onAttempts?: (count:number) => void
}) {
  const [value,setValue] = useState('')
  const [verified,setVerified] = useState(false)
  const [busy,setBusy] = useState(false)
  const [remaining,setRemaining] = useState(item.maxHandoverAttempts-item.handoverAttempts)
  const [message,setMessage] = useState('')
  const [stale,setStale] = useState(false)
  const deadline = Date.parse(item.handoverExpiresAt)
  const [expired,setExpired] = useState(() => Date.now() > deadline)
  const locked = item.isHandoverLocked || remaining <= 0
  useEffect(() => {
    if (expired || locked) return
    const check = () => { if (Date.now() > deadline) setExpired(true) }
    const timer = window.setTimeout(check, Math.max(0,deadline-Date.now()+1))
    window.addEventListener('focus',check)
    return () => { window.clearTimeout(timer); window.removeEventListener('focus',check) }
  },[deadline,expired,locked])

  const compact = value.replace(/[\s-]/g,'')
  const ready = !busy && (!desk || verified) && /^[a-zA-Z0-9]{6}$/.test(compact)
  function recordRemaining(count: number) {
    setRemaining(count)
    onAttempts?.(item.maxHandoverAttempts-count)
  }
  async function send(event: FormEvent) {
    event.preventDefault()
    if (!ready) return
    if (Date.now() > deadline) return setExpired(true)
    setBusy(true)
    setValue('')
    setMessage('')
    try {
      const response = await apiClient('/api/v1/claims/'+item.claimId+'/confirm-handover',{
        method:'POST', cache:'no-store', headers:{'Content-Type':'application/json'},
        body:JSON.stringify({handoverCode:compact.toUpperCase(), ...(desk && {verifiedStudentId:verified})}),
      })
      if (response.ok) return done()
      if (response.status===423) return recordRemaining(0)
      const issue = await response.json()
      if (response.status===409 && issue.code==='HANDOVER_EXPIRED') return setExpired(true)
      if ([403,404,409].includes(response.status)) return setStale(true)
      if (response.status===400 && typeof issue.remainingAttempts==='number') {
        recordRemaining(issue.remainingAttempts)
        return setMessage('Mã chưa đúng. Hãy đối chiếu lại với người nhận.')
      }
      setMessage('Chưa xác nhận được. Hãy kiểm tra lại hồ sơ.')
    } catch {
      setMessage('Chưa rõ kết quả bàn giao. Hãy tải lại hồ sơ để kiểm tra.')
    } finally { setBusy(false) }
  }

  if (locked || expired) return <NoticeBanner tone="rust">
    {locked ? 'Mã đã bị khóa.' : 'Mã đã hết hạn.'} Hãy liên hệ kiểm duyệt viên để xét lại yêu cầu.
  </NoticeBanner>
  if (stale) return <NoticeBanner tone="ochre">Hồ sơ hoặc quyền bàn giao đã thay đổi.{' '}
    <button onClick={() => location.reload()}>Tải lại trạng thái</button></NoticeBanner>
  const [date,time] = vietnamTime(item.handoverExpiresAt).split('T')
  return <form className="handover" onSubmit={send} aria-label="Xác nhận bàn giao">
    <div className="handover-info">
      {desk && <label className="handover-card-check">
        <input type="checkbox" checked={verified} disabled={busy} onChange={e=>setVerified(e.target.checked)} />
        Đã đối chiếu Thẻ SV
      </label>}
      <time dateTime={item.handoverExpiresAt}><Clock3 size={16} aria-hidden="true" />
        Hạn {time} ngày {date.split('-').reverse().join('/')}</time>
      <strong aria-live="polite">Còn {remaining} lượt</strong>
    </div>
    {message && <NoticeBanner tone="rust">{message}</NoticeBanner>}
    <div className="handover-entry">
      <input type="password" value={value} disabled={busy} onChange={e=>setValue(e.target.value)}
        autoComplete="one-time-code" spellCheck={false} aria-label="Mã 6 ký tự" placeholder="Mã 6 ký tự" />
      <button className="cf-action" disabled={!ready}>
        <CheckCheck size={18} aria-hidden="true" />{busy ? 'Đang xác nhận…' : 'Xác nhận đã trao trả'}
      </button>
    </div>
  </form>
}

export function FinderHandoverCard({item}: {item:FinderItem}) {
  const [finished,setFinished] = useState(false)
  return <article className="finder-exchange">
    <a href={'/reports/'+item.foundReportId}><code>{item.foundCaseCode}</code>{item.foundTitle}</a>
    <ChainOfCustodyStrip type="FOUND" mode="HELD_BY_FINDER" status={finished ? 'RESOLVED' : 'AWAITING_HANDOVER'} />
    {finished ? <NoticeBanner tone="teal">Đã bàn giao đồ cho {item.claimantDisplayName}.</NoticeBanner> : <>
      <p>Người nhận <strong>{item.claimantDisplayName}</strong></p>
      <HandoverForm item={item} desk={false} done={()=>setFinished(true)} />
    </>}
  </article>
}

export function FinderHandovers() {
  const [items,setItems] = useState<FinderItem[]>()
  const [error,setError] = useState(false)
  useEffect(()=>{
    const controller = new AbortController()
    apiClient('/api/v1/me/finder-handovers',{signal:controller.signal,cache:'no-store'})
      .then(response=>response.ok ? response.json() : Promise.reject())
      .then(result=>setItems(result.items))
      .catch(()=>{if(!controller.signal.aborted) setError(true)})
    return ()=>controller.abort()
  },[])
  return <main className="finder-handovers">
    <h1>Tin tôi đã đăng</h1>
    <h2><Handshake size={22} aria-hidden="true" />Chờ bàn giao</h2>
    {error ? <NoticeBanner tone="rust">Chưa tải được danh sách. <button onClick={()=>location.reload()}>Thử lại</button></NoticeBanner>
      : !items ? <p role="status">Đang tải…</p>
      : items.length===0 ? <p>Bạn không có món đồ nào đang chờ bàn giao.</p>
      : <>
        <p>Chỉ nhập mã khi gặp trực tiếp người nhận và đã đối chiếu món đồ.</p>
        {items.map(item=><FinderHandoverCard key={item.claimId} item={item} />)}
      </>}
  </main>
}
