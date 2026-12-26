import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { PublicFeed } from './PublicFeed'

const row = {
  id: 'a21a41d5-0cb6-4f7e-a8aa-326b895aeb84', caseCode: 'FND-0025', status: 'UNDER_VERIFICATION',
  type: 'FOUND', title: 'Thẻ tên An Nguyễn', categoryCode: 'DOCUMENTS_CARDS', categoryName: 'Thẻ sinh viên',
  zoneCode: 'LIBRARY', zoneName: 'Thư viện Trung tâm', occurredAt: '2026-02-01T17:12:00Z',
  createdAt: '2026-02-02T08:12:00Z', maskedIdentifier: '***044', matchSnippet: 'Gần bàn đọc',
  handoverMode: 'DROPPED_AT_DESK', thumbnail: { id: '1', sortOrder: 0, isBlurred: true, previewUrl: '/blur.webp' },
}
const content = {items:[row],meta:{page:1,pageSize:1,totalItems:2,totalPages:2}}
const empty = {items:[],meta:{page:1,pageSize:20,totalItems:0,totalPages:0}}
function serve(get: (params: URLSearchParams) => Response | Promise<Response>) {
  vi.stubGlobal('fetch', async (path: string) => {
    if (path.endsWith('/categories')) return Response.json([{code:'DOCUMENTS_CARDS', name:'Thẻ sinh viên', forceBlurFound:true}])
    if (path.endsWith('/zones')) return Response.json([{code:'LIBRARY', name:'Thư viện Trung tâm', adjacentZoneCodes:[]}])
    return get(new URL(path, location.origin).searchParams)
  })
}
afterEach(() => { cleanup(); vi.unstubAllGlobals(); history.replaceState(null,'','/') })

test('shows public context, masked card, snippet and verification label without counts', async () => {
  history.replaceState(null,'','/?q=doc&pageSize=1')
  serve(params => Response.json(params.get('q') === 'doc' ? content : empty))
  render(<PublicFeed />)
  const link = await screen.findByRole('link', {name:row.title})
  expect(link.getAttribute('href')).toBe('/reports/' + row.id)
  expect(screen.getByText('Đang xác minh')).toBeTruthy()
  expect(screen.getByText('MSSV ***044')).toBeTruthy()
  expect(screen.getByText('Che MSSV')).toBeTruthy()
  expect(screen.getByText('Khớp mô tả: Gần bàn đọc')).toBeTruthy()
  expect(screen.getByRole('article').textContent).not.toMatch(/yêu cầu|UNDER_VERIFICATION|FOUND/)
  expect(screen.getByRole('article').textContent).toContain('02/02')
  fireEvent.click(screen.getByRole('button',{name:'Trang sau'}))
  expect(new URLSearchParams(location.search).get('page')).toBe('2')
  fireEvent.click(screen.getByRole('button',{name:'Xóa tìm kiếm'}))
  expect(location.search).not.toMatch(/q=|page=/)
  expect(await screen.findByText('Đăng tin báo mất')).toBeTruthy()
})

test('persists combined filters, clears them and ignores stale searches', async () => {
  let resume!: (response: Response) => void
  const stale = new Promise<Response>(done => { resume = done })
  serve(params => params.get('q') === 'cu' && !params.has('zoneCode') ? stale : Response.json(params.has('zoneCode') ? empty : content))
  render(<PublicFeed />)
  await screen.findByText(row.title)
  const input = screen.getByRole('searchbox')
  fireEvent.change(input,{target:{value:'cu'}})
  fireEvent.submit(screen.getByRole('search'))
  expect(screen.queryByText(row.title)).toBeNull()
  const filters = screen.getByRole('button',{name:'Bộ lọc'})
  fireEvent.click(filters)
  expect(filters.getAttribute('aria-expanded')).toBe('true')
  fireEvent.change(screen.getByLabelText('Khu vực'),{target:{value:'LIBRARY'}})
  fireEvent.click(screen.getByLabelText('Hiện cả đồ đã trao trả'))
  resume(Response.json(content))
  await screen.findByText('Đăng tin báo mất')
  expect(screen.queryByText(row.title)).toBeNull()
  expect(Object.fromEntries(new URLSearchParams(location.search))).toEqual({q:'cu', zoneCode:'LIBRARY', includeResolved:'true'})
  fireEvent.click(screen.getByRole('button',{name:'Xóa bộ lọc'}))
  expect(location.search).toBe('')
  expect(await screen.findByText(row.title)).toBeTruthy()
})

test('recovers from an unavailable feed without changing the search', async () => {
  history.replaceState(null,'','/?q=the')
  let failed = true
  serve(() => failed ? new Response(null,{status:503}) : Response.json(content))
  render(<PublicFeed />)
  expect(await screen.findByRole('alert')).toBeTruthy()
  failed = false
  fireEvent.click(screen.getByRole('button',{name:'Thử lại'}))
  expect(await screen.findByText(row.title)).toBeTruthy()
  expect(location.search).toBe('?q=the')
})
