import { useEffect, useState } from 'react'
import { Check, ChevronDown, MapPin, Package, RefreshCw, ScanSearch, ShieldCheck, X } from 'lucide-react'
import { apiClient } from '../../shared/apiClient'
import { BlurredPrivacyImage, NoticeBanner } from '../../shared/components'
import { StatusLabelMap } from '../../shared/StatusLabelMap'
import type { Card } from '../reports/PublicFeed'
import { photoUrl, vietnamTime } from '../reports/reportClient'
import './matches.css'

type Match = {
  id: string, candidateReport: Card, confidenceTier: keyof typeof StatusLabelMap.match, publicReasons: string[],
  studentBreakdown: { textBandPercent: number, imageBandPercent: number | null, contextBandPercent: number, usedImageWeight: boolean }
}

class MatchError extends Error {}

async function request(path: string, post = false) {
  const response = await apiClient('/api/v1/' + path, {method:post ? 'POST' : 'GET'})
  if (response.ok) return response
  if (response.status === 429) {
    const seconds = Number(response.headers.get('Retry-After')) || 60
    throw new MatchError('Bạn vừa tính lại nhiều lần. Hãy thử lại sau ' + seconds + ' giây.')
  }
  if (response.status === 409) throw new MatchError('Tin đã ngừng nhận gợi ý. Hãy chọn tin khác.')
  if ([403,404].includes(response.status)) throw new MatchError('Gợi ý không còn khả dụng. Hãy tải lại trang.')
  throw new MatchError('Chưa thể tải gợi ý. Vui lòng thử lại.')
}

export async function activeReports(): Promise<Card[]> {
  const reports = new Map<string,Card>()
  for (let page = 1; ; page++) {
    const response = await request('me/reports?pageSize=50&page=' + page)
    const { items, meta } = await response.json()
    for (const item of items) {
      if (item.status === 'OPEN' || (item.type === 'FOUND' && item.status === 'UNDER_VERIFICATION')) reports.set(item.id,item)
    }
    if (page >= meta.totalPages) return [...reports.values()]
  }
}

function TenTickMatchMeter({label, value}: {label: string, value: number | null}) {
  return <div className="match-meter"><span>{label}</span>
    {value == null ? <span>Chưa có ảnh</span> : <>
      <span role="meter" aria-label={label} aria-valuenow={value} aria-valuemin={0} aria-valuemax={100}
        aria-valuetext={'Khoảng ' + value + '%'}>
        {Array.from({length:10}, (_,i) => <i aria-hidden="true" key={i} data-lit={i*10 < value} />)}
      </span>
      <span aria-hidden="true">~{value}%</span>
    </>}
  </div>
}

function Suggestion({source, item, busy, hide}: {source: Card, item: Match, busy: boolean, hide: () => void}) {
  const { candidateReport: other, studentBreakdown: scores, confidenceTier: tier } = item
  const photo = other.thumbnail
  const time = vietnamTime(other.occurredAt)
  const target = '/reports/' + other.id
  return <article className="match-row">
    <div className="match-thumb">
      {photo ? <BlurredPrivacyImage {...photo} alt="" renew={() => photoUrl(other.id,photo.id,'public')} /> :
        <Package size={32} aria-label="Tin chưa có ảnh" />}
    </div>
    <div className="match-title">
      <strong data-tier={tier}>{StatusLabelMap.match[tier]}</strong>
      <h2><a href={target}>{other.title}</a></h2>
      <p><MapPin size={15} aria-hidden="true" />{other.zoneName ?? 'Chưa rõ khu vực'} · <time dateTime={other.occurredAt}>
        {time.slice(8,10)}/{time.slice(5,7)} lúc {time.slice(11)}</time></p>
    </div>
    <div className="match-reasons">
      <ul>{item.publicReasons.map(reason => <li key={reason}><Check size={15} aria-hidden="true" />{reason}</li>)}</ul>
      <details>
        <summary>Chi tiết độ khớp<ChevronDown size={17} aria-hidden="true" /></summary>
        <TenTickMatchMeter label="Văn bản" value={scores.textBandPercent} />
        <TenTickMatchMeter label="Hình ảnh" value={scores.usedImageWeight ? scores.imageBandPercent : null} />
        <TenTickMatchMeter label="Ngữ cảnh" value={scores.contextBandPercent} />
        {!scores.usedImageWeight && <p>Tự động điều chỉnh trọng số 70% Văn bản / 30% Ngữ cảnh do chưa có ảnh đối chiếu</p>}
      </details>
    </div>
    {source.type === 'LOST' && <div className="match-actions">
      <a className="cf-action" href={target + '?' + new URLSearchParams({foundReportId:other.id,lostReportId:source.id})}>
        <ShieldCheck size={18} aria-hidden="true" />Đây là đồ của tôi — Gửi xác minh</a>
      <button disabled={busy} onClick={hide}><X size={17} aria-hidden="true" />Không phải đồ của tôi</button>
    </div>}
  </article>
}

function Results({source}: {source: Card}) {
  const [items,setItems] = useState<Match[]>()
  const [busy,setBusy] = useState(true)
  const [error,setError] = useState('')
  const [hidden,setHidden] = useState(false)
  const path = 'reports/' + source.id + '/matches'
  async function load(action: 'read' | 'recompute' | 'hide', id?: string) {
    setBusy(true)
    setError('')
    setHidden(false)
    try {
      if (action === 'hide') {
        await request('matches/' + id + '/dismiss',true)
        setItems(previous => previous?.filter(item => item.id !== id))
        setHidden(true)
      }
      const response = action === 'recompute' ? await request(path + '/recompute',true) : await request(path)
      setItems((await response.json()).items)
    } catch (e) {
      setError(e instanceof MatchError ? e.message : 'Chưa thể tải gợi ý. Vui lòng thử lại.')
    } finally { setBusy(false) }
  }
  useEffect(() => { void load('read') }, [path])
  return <>
    <div className="match-summary">
      <strong role="status">{busy ? 'Đang cập nhật…' : items?.length ? items.length + ' gợi ý phù hợp' : ''}</strong>
      <button disabled={busy} onClick={() => load('recompute')}><RefreshCw size={16} aria-hidden="true" />Tính lại gợi ý</button>
    </div>
    {error && <NoticeBanner tone="rust">{error} <button onClick={() => load('read')} disabled={busy}>Tải lại</button></NoticeBanner>}
    {hidden && <NoticeBanner tone="teal">Đã ẩn gợi ý khỏi danh sách.</NoticeBanner>}
    {!items && busy && <div className="cf-skeleton" />}
    {items?.map(item => <Suggestion key={item.id} source={source} item={item} busy={busy} hide={() => load('hide',item.id)} />)}
    {!busy && !error && items?.length === 0 && <div className="match-empty">
      <ScanSearch size={36} aria-hidden="true" /><h2>Chưa có gợi ý khớp</h2>
      <p>{source.type === 'LOST' ? 'Bạn sẽ nhận thông báo khi có tin nhặt được phù hợp.' : 'Hãy quay lại khi có thêm tin báo mất.'}</p>
      <a href="/">Tìm trên bảng tin</a>
    </div>}
  </>
}

export function Matches() {
  const [reports,setReports] = useState<Card[]>()
  const [id,setId] = useState(() => new URLSearchParams(location.search).get('reportId'))
  const [failure,setFailure] = useState(false)
  useEffect(() => {
    let live = true
    activeReports().then(rows => { if (live) setReports(rows) }).catch(() => { if (live) setFailure(true) })
    function restore(event: PageTransitionEvent) { if (event.persisted) location.reload() }
    window.addEventListener('pageshow',restore)
    return () => { live = false; window.removeEventListener('pageshow',restore) }
  }, [])
  const source = id !== null ? reports?.find(r => r.id === id) : reports?.find(r => r.type === 'LOST') ?? reports?.[0]
  const select = (value: string) => {
    history.replaceState(null,'','/matches?reportId=' + value)
    setId(value)
  }
  return <main className="matches">
    <h1>Gợi ý khớp</h1>
    <p>Chọn tin của bạn để đối chiếu với những món đồ trên bảng tin.</p>
    {failure ? <NoticeBanner tone="rust">Chưa tải được tin của bạn. <button onClick={() => location.reload()}>Thử lại</button></NoticeBanner>
      : !reports ? <div className="cf-skeleton" aria-label="Đang tải tin" /> : <>
        {id !== null && !source && <NoticeBanner tone="ochre">Tin này không còn trong danh sách đối chiếu của bạn.</NoticeBanner>}
        {!reports.length ? <div className="match-empty">
          <ScanSearch size={36} aria-hidden="true" /><h2>Bạn chưa có tin đang mở</h2>
          <a className="cf-action" href="/reports/new">Đăng tin mới</a></div>
          : <div className="match-selector">
            <div role="group" aria-label="Loại tin của bạn">
              {(['LOST','FOUND'] as const).map(kind => {
                const options = reports.filter(r => r.type === kind)
                return <button key={kind} aria-pressed={source?.type === kind} disabled={!options.length}
                  onClick={() => { if (source?.type !== kind) select(options[0].id) }}>{kind === 'LOST' ? 'Báo mất' : 'Nhặt được'} ({options.length})</button>
              })}
            </div>
            {source && <select aria-label="Tin đang đối chiếu" value={source.id} onChange={e => select(e.target.value)}>
              {reports.filter(r => r.type === source.type).map(r => <option key={r.id} value={r.id}>{r.title} · {r.caseCode}</option>)}
            </select>}
          </div>}
        {source && <Results key={source.id} source={source} />}
      </>}
  </main>
}
