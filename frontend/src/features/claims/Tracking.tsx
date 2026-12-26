import { useEffect, useState } from 'react'
import { ArrowLeft, ArrowRight, ClipboardList, FileSearch, Package, Plus, Search } from 'lucide-react'
import { apiClient } from '../../shared/apiClient'
import { ChainOfCustodyStrip, NoticeBanner } from '../../shared/components'
import { reportLabel } from '../../shared/StatusLabelMap'
import type { Card } from '../reports/PublicFeed'
import { OwnerActions } from '../reports/ReportDetail'
import { Submitted, type Claim } from './BlindProofClaimModal'
import { FinderHandoverCard, type FinderItem } from './Handover'
import { PickupSlipBand } from './PickupSlipBand'
import './tracking.css'

type Page<T> = {items:T[], meta:{page:number, totalPages:number, totalItems:number}}
type Overview = {
  reports: Page<Card>, claims: Page<Claim>, exchanges: FinderItem[], tickets: Claim[]
}

async function load<T>(path: string, signal: AbortSignal): Promise<T> {
  const response = await apiClient('/api/v1/me/' + path, {cache:'no-store',signal})
  if (!response.ok) throw Error()
  return response.json()
}

async function overview(reportsPage: number, claimsPage: number, signal: AbortSignal): Promise<Overview> {
  const getClaims = (page: number) => load<Page<Claim>>('claims?page=' + page, signal)
  const [reports, claims, handovers] = await Promise.all([
    load<Page<Card>>('reports?page=' + reportsPage, signal),
    getClaims(claimsPage),
    load<{items:FinderItem[]}>('finder-handovers', signal),
  ])
  // Approved claims form the leading pages, independent of the visible history page.
  const tickets = new Map<string,Claim>()
  for (let page = 1; page <= claims.meta.totalPages; page++) {
    const current = page === claimsPage ? claims : await getClaims(page)
    for (const claim of current.items) {
      if (claim.status === 'APPROVED' && claim.pickupSlip) tickets.set(claim.id, claim)
    }
    if (!current.items.length || current.items.some(c => !c.pickupSlip)) break
  }
  return {reports, claims, exchanges:handovers.items, tickets:[...tickets.values()]}
}

function Empty({claims}: {claims:boolean}) {
  const Icon = claims ? FileSearch : Package
  return <div className="tracking-empty">
    <Icon size={32} aria-hidden="true" />
    <h2>{claims ? 'Bạn chưa gửi yêu cầu nhận đồ' : 'Bạn chưa đăng tin nào'}</h2>
    {claims ? <a className="cf-action" href="/"><Search size={18} aria-hidden="true" />Tìm trên bảng tin</a>
      : <a className="cf-action" href="/reports/new"><Plus size={18} aria-hidden="true" />Đăng tin mới</a>}
  </div>
}

function Title({item, claim}: {item: Card, claim?: Claim}) {
  const label = <><code>{item.caseCode}</code>{item.title}</>
  const hidden = claim && ['CLOSED','REMOVED'].includes(item.status)
  return <h2>{hidden ? label : <a href={'/reports/' + item.id + (claim ? '?claimId=' + claim.id : '')}>{label}</a>}</h2>
}

function Mine({report, exchange}: {report:Card,exchange?:FinderItem}) {
  const [item,setItem] = useState(report)
  if (exchange && item.status === 'AWAITING_HANDOVER' && item.handoverMode === 'HELD_BY_FINDER') {
    return <FinderHandoverCard item={exchange} />
  }
  return <article className="tracking-row">
    <Title item={item} />
    <div className="tracking-meta"><span>{item.type === 'FOUND' ? 'Nhặt được' : 'Báo mất'}</span>
      <span>{item.zoneName || 'Chưa rõ khu vực'}</span>
      {item.status !== 'CLOSED' && item.status !== 'REMOVED' && <strong>{reportLabel(item.status,item.type)}</strong>}
    </div>
    <ChainOfCustodyStrip type={item.type} status={item.status} mode={item.handoverMode ?? undefined} />
    <OwnerActions item={item} onChange={next => setItem({...item,status:next.status})} />
  </article>
}

function RequestRow({initial}: {initial:Claim}) {
  const [claim,setClaim] = useState(initial)
  return <article className="tracking-row">
    <Title item={claim.foundReport} claim={claim} />
    <Submitted item={claim.foundReport} claim={claim} onChange={setClaim} inline />
  </article>
}

export function Tracking() {
  const [requests,setRequests] = useState(false)
  const [reportsPage,setReportsPage] = useState(1)
  const [claimsPage,setClaimsPage] = useState(1)
  const [data,setData] = useState<Overview>()
  const [error,setError] = useState(false)
  const [version,setVersion] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    const restore = (e: PageTransitionEvent) => { if (e.persisted) location.reload() }
    window.addEventListener('pageshow',restore)
    overview(reportsPage,claimsPage,controller.signal)
      .then(value => { if (!controller.signal.aborted) setData(value) })
      .catch(() => { if (!controller.signal.aborted) setError(true) })
    return () => { controller.abort(); window.removeEventListener('pageshow',restore) }
  },[reportsPage,claimsPage,version])
  const meta = requests ? data?.claims.meta : data?.reports.meta
  function changePage(page: number) {
    setData(undefined)
    if (requests) setClaimsPage(page)
    else setReportsPage(page)
    window.scrollTo(0,0)
  }
  function switchTab(next: boolean) {
    if (requests === next) return
    setRequests(next)
    setData(undefined)
    setError(false)
    setVersion(v => v + 1)
  }
  const exchanges = new Map(data?.exchanges.map(e => [e.foundReportId,e]))
  return <main className="tracking">
    <h1>Của tôi</h1>
    {data?.tickets.map(claim => <div className="tracking-ticket" key={claim.id}>
      <Title item={claim.foundReport} claim={claim} />
      <PickupSlipBand slip={claim.pickupSlip!} locked={claim.isHandoverLocked} />
    </div>)}
    <div className="tracking-tabs" role="group" aria-label="Theo dõi cá nhân">
      <button aria-pressed={!requests} onClick={() => switchTab(false)}><Package size={18} aria-hidden="true" />Tin đã đăng</button>
      <button aria-pressed={requests} onClick={() => switchTab(true)}><ClipboardList size={18} aria-hidden="true" />Yêu cầu nhận đồ</button>
    </div>
    {error ? <NoticeBanner tone="rust">Chưa thể tải dữ liệu của bạn.{' '}
      <button className="proof-link" onClick={() => { setError(false); setVersion(v=>v+1) }}>Thử lại</button>
    </NoticeBanner> : !data || !meta ? <p role="status">Đang tải…</p>
      : !meta.totalItems ? <Empty claims={requests} /> : <>
        {requests ? data.claims.items.map(claim => <RequestRow key={claim.id} initial={claim} />)
          : data.reports.items.map(item => <Mine key={item.id} report={item} exchange={exchanges.get(item.id)} />)}
        {(meta.page>1 || meta.totalPages>1) && <nav className="tracking-pages" aria-label="Phân trang">
          <button disabled={meta.page<=1} onClick={() => changePage(meta.page-1)}>
            <ArrowLeft size={16} aria-hidden="true" />Trang trước</button>
          <span>{meta.page} / {meta.totalPages}</span>
          <button disabled={meta.page>=meta.totalPages} onClick={() => changePage(meta.page+1)}>
            Trang sau<ArrowRight size={16} aria-hidden="true" /></button>
        </nav>}
      </>}
  </main>
}
