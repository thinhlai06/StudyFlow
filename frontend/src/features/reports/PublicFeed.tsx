import { useEffect, useRef, useState } from 'react'
import { ArrowLeft, ArrowRight, CalendarDays, MapPin, Package, Search, SearchX, SlidersHorizontal, X } from 'lucide-react'
import { apiClient } from '../../shared/apiClient'
import { BlurredPrivacyImage, NoticeBanner } from '../../shared/components'
import { reportLabel, StatusLabelMap, type ReportStatus } from '../../shared/StatusLabelMap'
import { useCatalog } from './CatalogFields'
import { MaskedBadge } from './FoundReport'
import { vietnamTime, type Photo } from './reportClient'
import './feed.css'

export type Card = {
  id: string, caseCode: string, type: 'LOST' | 'FOUND', status: ReportStatus, title: string,
  categoryCode: string, categoryName: string, zoneName?: string | null, occurredAt: string,
  maskedIdentifier?: string | null, handoverMode?: keyof typeof StatusLabelMap.handover | null,
  thumbnail?: Photo | null, matchSnippet?: string | null
}
type Page = { items: Card[], meta: { page: number, totalItems: number, totalPages: number } }
type Update = (key: string, value: string) => void

function ReportLedgerRow({ item }: { item: Card }) {
  const photo = item.thumbnail
  const card = item.categoryCode === 'DOCUMENTS_CARDS'
  const found = item.type === 'FOUND'
  const local = vietnamTime(item.occurredAt)
  const path = '/reports/' + item.id
  async function renew() {
    const response = await apiClient('/api/v1' + path + '/images/' + photo!.id + '/url?variant=public')
    if (!response.ok) throw new Error()
    return (await response.json()).url
  }
  return <article className="feed-row">
    <div className="feed-thumb">
      {photo ? <BlurredPrivacyImage {...photo} card={card} alt="" renew={renew} /> :
        <Package size={32} aria-label="Chưa có ảnh" />}
    </div>
    <div className="feed-copy">
      <div className="feed-byline">
        <strong className={found ? 'feed-found' : 'feed-lost'}>{found ? 'Nhặt được' : 'Báo mất'}</strong>
        <span>{item.caseCode}</span>
        <time dateTime={item.occurredAt} title={local.replace('T', ' ')}>
          {local.slice(8,10)}/{local.slice(5,7)} · {local.slice(11)}
        </time>
      </div>
      <h3><a href={path}>{item.title}</a></h3>
      {card && <MaskedBadge value={item.maskedIdentifier?.replace(/^\*{4,}/, '***')} />}
      {item.matchSnippet && <p className="feed-snippet">Khớp mô tả: {item.matchSnippet}</p>}
      <p className="feed-zone"><MapPin size={15} aria-hidden="true" />{item.zoneName ?? 'Chưa rõ khu vực'}</p>
      <p className="feed-info">{item.categoryName}{item.handoverMode && ' · ' + StatusLabelMap.handover[item.handoverMode]}</p>
      {item.status !== 'OPEN' && <strong className="feed-state">{reportLabel(item.status,item.type)}</strong>}
    </div>
  </article>
}

function Filters({ params, update }: {params: URLSearchParams, update: Update}) {
  const { catalog, failure, retry } = useCatalog()
  const [expanded, setExpanded] = useState(false)
  const hasFilters = ['categoryCode', 'zoneCode', 'dateFrom', 'dateTo'].some(key => params.has(key))
  const from = params.get('dateFrom') ?? ''
  const to = params.get('dateTo') ?? ''
  return <aside className="feed-filters" aria-label="Bộ lọc">
    <h2><SlidersHorizontal size={18} aria-hidden="true" />Bộ lọc</h2>
    <div className="feed-chips">
      <div role="group" aria-label="Loại tin" className="feed-types">
        {[['','Tất cả'],['LOST','Báo mất'],['FOUND','Nhặt được']].map(([type,label]) =>
          <button type="button" key={type} aria-pressed={(params.get('type') ?? '') === type}
            onClick={() => update('type',type)}>{label}</button>)}
      </div>
      <button type="button" className="feed-toggle" aria-expanded={expanded} aria-controls="feed-options"
        data-active={hasFilters} onClick={() => setExpanded(!expanded)}>
        <SlidersHorizontal size={16} aria-hidden="true" />Bộ lọc
      </button>
    </div>
    <div id="feed-options" className="feed-options" data-expanded={expanded}>
      {([['categoryCode','Danh mục',catalog?.categories],['zoneCode','Khu vực',catalog?.zones]] as const)
        .map(([key,label,items]) =>
          <label key={key} className="feed-select">
            <span>{label}</span>
            <select aria-label={label} disabled={!items} value={params.get(key) ?? ''}
              onChange={e => update(key,e.target.value)}>
              <option value="">{label === 'Khu vực' ? 'Mọi khu vực' : 'Mọi danh mục'}</option>
              {items?.map(item => <option key={item.code} value={item.code}>{item.name}</option>)}
            </select>
          </label>)}
      <div className="feed-dates">
        <label>Từ ngày<input type="date" value={from} max={to || undefined}
          onChange={e => update('dateFrom',e.target.value)} /></label>
        <label>Đến ngày<input type="date" value={to} min={from || undefined}
          onChange={e => update('dateTo',e.target.value)} /></label>
      </div>
    </div>
    {failure && <NoticeBanner tone="rust">{failure}<button onClick={retry}>Thử lại</button></NoticeBanner>}
    <label className="feed-check">
      <input type="checkbox" checked={params.get('includeResolved') === 'true'}
        onChange={e => update('includeResolved', e.target.checked ? 'true' : '')} />
      Hiện cả đồ đã trao trả
    </label>
  </aside>
}

function Results({ query, update, clear }: {query: string, update: Update, clear: () => void}) {
  const [page, setPage] = useState<Page>()
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    async function load() {
      const response = await apiClient('/api/v1/reports' + (query ? '?' + query : ''), { signal })
      if (response.status === 400) {
        if (!signal.aborted) setError('Bộ lọc không hợp lệ. Hãy kiểm tra khoảng ngày và các lựa chọn.')
        return
      }
      if (!response.ok) throw new Error()
      const result = await response.json()
      if (!signal.aborted) setPage(result)
    }
    load().catch(() => { if (!signal.aborted) setError('Chưa tải được bảng tin. Hãy kiểm tra kết nối.') })
    return () => controller.abort()
  }, [query, attempt])
  const { totalItems, totalPages, page: current } = page?.meta ?? {}
  const hasPages = current && totalPages && totalPages > 1
  function move(n: number) {
    update('page',n === 1 ? '' : String(n))
    window.requestAnimationFrame(() => document.querySelector<HTMLElement>('.feed-results')?.focus())
  }
  return <section className="feed-results" tabIndex={-1} aria-label="Danh sách tin">
    <div className="feed-count">
      <h2 aria-live="polite">{page ? totalItems + ' tin' : 'Bảng tin'}</h2>
      {query && <button onClick={clear}>Xóa bộ lọc</button>}
    </div>
    {error ? <NoticeBanner tone="rust">{error}
      <button onClick={() => { setError(''); setAttempt(n => n+1) }}>Thử lại</button>
    </NoticeBanner> : !page ? <div role="status">Đang tải bảng tin…<div className="cf-skeleton" /></div> :
      page.items.length ? <>
        {page.items.map(item => <ReportLedgerRow key={item.id} item={item} />)}
        {hasPages ? <nav aria-label="Phân trang" className="feed-paging">
          <button disabled={current <= 1} onClick={() => move(current - 1)}>
            <ArrowLeft size={16} aria-hidden="true" />Trang trước</button>
          <span>Trang {current}/{totalPages}</span>
          <button disabled={current >= totalPages} onClick={() => move(current + 1)}>
            Trang sau<ArrowRight size={16} aria-hidden="true" /></button>
        </nav> : null}
      </> : <div className="feed-empty">
        <SearchX size={40} aria-hidden="true" />
        <h3>{totalItems ? 'Trang này chưa có tin' : query ? 'Không tìm thấy tin phù hợp' : 'Chưa có tin nào'}</h3>
        <p>{totalItems ? 'Hãy quay lại trang đầu để xem những tin hiện có.' :
          query ? 'Thử từ khóa ngắn hơn hoặc mở rộng khu vực tìm kiếm.' :
            'Bạn vừa mất đồ? Hãy đăng tin để mọi người cùng tìm.'}</p>
        {totalItems ? <button className="cf-action" onClick={() => move(1)}>Về trang đầu</button> :
          <a className="cf-action" href="/reports/new?type=LOST">Đăng tin báo mất</a>}
      </div>}
  </section>
}

const keys = ['q', 'type', 'categoryCode', 'zoneCode', 'dateFrom', 'dateTo', 'includeResolved', 'page', 'pageSize']
function readQuery() {
  const raw = new URLSearchParams(location.search)
  return new URLSearchParams(keys.flatMap(key => raw.get(key) ? [[key,raw.get(key)!]] : []))
}

export function PublicFeed() {
  const [params, setParams] = useState(readQuery)
  const [draft, setDraft] = useState(params.get('q') ?? '')
  const input = useRef<HTMLInputElement>(null)
  useEffect(() => {
    function restore() {
      const next = readQuery()
      setParams(next)
      setDraft(next.get('q') ?? '')
    }
    window.addEventListener('popstate',restore)
    return () => window.removeEventListener('popstate',restore)
  }, [])
  function apply(next: URLSearchParams) {
    if (params.toString() !== next.toString()) history.pushState(null,'',next.size ? '/?' + next : '/')
    setParams(next)
  }
  function update(key: string, value: string) {
    const next = new URLSearchParams(params)
    if (key !== 'page') next.delete('page')
    if (value) next.set(key,value)
    else next.delete(key)
    apply(next)
  }
  function clear() {
    setDraft('')
    apply(new URLSearchParams())
    input.current?.focus()
  }
  const query = params.toString()
  const from = params.get('dateFrom')
  const to = params.get('dateTo')
  return <main className="feed">
    <header className="feed-header">
      <div><h1>Bảng tin khuôn viên</h1><p>Tìm và trao trả đồ thất lạc trong trường.</p></div>
      <form role="search" onSubmit={e => { e.preventDefault(); update('q',draft.trim()) }}>
        <Search size={20} aria-hidden="true" />
        <input ref={input} type="search" aria-label="Tìm kiếm" placeholder="Tên đồ vật, mã tin…"
          maxLength={120} value={draft} onChange={e => setDraft(e.target.value)} />
        {(draft || params.has('q')) && <button type="button" aria-label="Xóa tìm kiếm"
          onClick={() => { setDraft(''); update('q',''); input.current?.focus() }}><X size={18} /></button>}
        <button className="cf-action" type="submit">Tìm</button>
      </form>
    </header>
    <Filters params={params} update={update} />
    {from && to && from > to ? <NoticeBanner tone="rust"><CalendarDays size={16} aria-hidden="true" />
      Ngày bắt đầu phải trước hoặc trùng ngày kết thúc.<button onClick={clear}>Xóa bộ lọc</button>
    </NoticeBanner> : <Results key={query} query={query} update={update} clear={clear} />}
  </main>
}
