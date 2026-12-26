import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from '../../app/App'

const lost = { id:'00000000-0000-4000-8000-000000000001', type:'LOST', title:'Đồng hồ của tôi',
  status:'OPEN', categoryCode:'ELECTRONICS', caseCode:'LST-01', occurredAt:'2026-01-01T23:00:00Z', zoneName:'Thư viện' }
const found = { ...lost, id:'00000000-0000-4000-8000-000000000002', type:'FOUND', title:'Đồng hồ xanh',
  caseCode:'FND-01', thumbnail:{ isBlurred:true, previewUrl:'/blur.webp', id:'image' } }
const second = { ...lost, id:'00000000-0000-4000-8000-000000000003', caseCode:'LST-02', title:'Đồng hồ khác' }
const item = { id:'pair', candidateReport:found, confidenceTier:'HIGH', publicReasons:['Cùng loại đồ vật','Cùng khu vực'],
  studentBreakdown:{textBandPercent:70, contextBandPercent:90, imageBandPercent:null, usedImageWeight:false},
  moderatorBreakdown:null, computedAt:'2026-01-02T00:00:00Z' }

function open(id: string, fetchOther?: (url: string, init: RequestInit) => Promise<Response>) {
  document.cookie = 'csrf_token=test; Path=/'
  history.replaceState(null,'','/matches?reportId=' + id)
  let hidden = false
  vi.stubGlobal('fetch', async (url: string, init: RequestInit = {}) => {
    if (url === '/health') return Response.json({demoMode:false})
    if (url === '/api/v1/auth/me') return Response.json({role:'USER',fullName:'An Nguyễn',id:'user'})
    if (url.startsWith('/api/v1/notifications')) return Response.json({unreadCount:0,items:[]})
    if (url.startsWith('/api/v1/me/reports')) {
      const page = Number(new URL(url,location.origin).searchParams.get('page') ?? 1)
      return Response.json({items:page === 1 ? [found,second] : [lost],meta:{page,totalPages:2}})
    }
    if (url === '/api/v1/matches/pair/dismiss' && init.method === 'POST' && new Headers(init.headers).get('X-CSRF-Token') === 'test') {
      hidden = true
      return new Response(null,{status:204})
    }
    if (url === '/api/v1/reports/' + lost.id + '/matches') {
      return Response.json({reportId:lost.id,threshold:0.55,scorerVersion:'v1.0',items:hidden ? [] : [item]})
    }
    if (url === '/api/v1/reports/' + found.id + '/matches') {
      return Response.json({reportId:found.id,items:[{...item,candidateReport:lost,confidenceTier:'POSSIBLE'}]})
    }
    if (fetchOther) return fetchOther(url,init)
    throw Error('Unexpected request')
  })
  render(<App />)
}
afterEach(() => {
  cleanup()
  history.replaceState(null,'','/')
  document.cookie = 'csrf_token=; Max-Age=0; Path=/'
  vi.unstubAllGlobals()
})

test('notification selects the correct report across pages and carries both ids into verification', async () => {
  open(lost.id)
  await screen.findByText('Khớp rất cao')
  expect(screen.getByText('Đã che mờ')).toBeTruthy()
  expect(screen.getByText('Cùng khu vực')).toBeTruthy()
  fireEvent.click(screen.getByText('Chi tiết độ khớp'))
  const text = screen.getByRole('meter',{name:'Văn bản'})
  expect(text.getAttribute('aria-valuenow')).toBe('70')
  expect(text.children).toHaveLength(10)
  expect(screen.getByText('Chưa có ảnh')).toBeTruthy()
  expect(screen.getByText(/70% Văn bản \/ 30% Ngữ cảnh/)).toBeTruthy()
  const link = screen.getByRole('link',{name:/Gửi xác minh/}) as HTMLAnchorElement
  expect(link.pathname).toBe('/reports/' + found.id)
  expect(Object.fromEntries(new URL(link.href).searchParams)).toEqual({foundReportId:found.id,lostReportId:lost.id})
  fireEvent.click(screen.getByRole('button',{name:'Không phải đồ của tôi'}))
  await screen.findByText('Chưa có gợi ý khớp')
  expect(screen.queryByText('Khớp rất cao')).toBeNull()
})

test('finder sees the reverse suggestion without owner controls', async () => {
  open(found.id)
  await screen.findByText('Có thể trùng khớp')
  const main = within(screen.getByRole('main'))
  expect(main.queryByText('Không phải đồ của tôi')).toBeNull()
  expect(main.queryByRole('link',{name:/Gửi xác minh/})).toBeNull()
  expect(main.getByRole('link',{name:lost.title}).getAttribute('href')).toBe('/reports/' + lost.id)
})

test('limited recompute keeps the current match and allows report switching', async () => {
  open(lost.id, async (url,init) => {
    if (url.endsWith('/matches/recompute') && init.method === 'POST') {
      return new Response(null,{status:429,headers:{'Retry-After':'27'}})
    }
    if (url.endsWith(second.id + '/matches')) {
      return Response.json({reportId:second.id,items:[{...item,confidenceTier:'MEDIUM'}]})
    }
    throw Error()
  })
  await screen.findByText('Khớp rất cao')
  fireEvent.click(screen.getByRole('button',{name:'Tính lại gợi ý'}))
  await screen.findByText(/27 giây/)
  expect(screen.getByText('Khớp rất cao')).toBeTruthy()
  fireEvent.change(screen.getByRole('combobox'),{target:{value:second.id}})
  await screen.findByText('Khớp khá cao')
  expect(screen.queryByText(/27 giây/)).toBeNull()
  expect(location.search).toBe('?reportId=' + second.id)
})

test('stale notification never silently opens a different report', async () => {
  open('missing')
  await screen.findByText(/Tin này không còn trong danh sách/)
  expect(screen.queryByRole('link',{name:/Gửi xác minh/})).toBeNull()
})

test('unreadable response shows a Vietnamese recovery message and retries the same report', async () => {
  let first = true
  open(second.id, async url => {
    if (!url.endsWith(second.id + '/matches')) throw Error()
    if (!first) return Response.json({reportId:second.id,items:[]})
    first = false
    return new Response('invalid')
  })
  expect((await screen.findByRole('alert')).textContent).toContain('Chưa thể tải gợi ý')
  fireEvent.click(screen.getByRole('button',{name:'Tải lại'}))
  await screen.findByText('Chưa có gợi ý khớp')
})

test('pressing the selected tab preserves the report selected by notification', async () => {
  open(lost.id)
  await screen.findByText('Khớp rất cao')
  fireEvent.click(screen.getByRole('button',{name:/Báo mất/}))
  expect(location.search).toBe('?reportId=' + lost.id)
})
