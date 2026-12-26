import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from '../../app/App'
import { ReportDetail } from './ReportDetail'

// jsdom lacks the native modal methods. Chrome checks real focus and Escape handling.
if (!HTMLDialogElement.prototype.showModal) {
  HTMLDialogElement.prototype.showModal = function () { this.open = true }
  HTMLDialogElement.prototype.close = function () { this.open = false }
}

const id = '626dccdc-c44e-4915-a4af-256ffe72de6b'
const base = {
  id, type:'LOST', status:'OPEN', title:'Thẻ tên An Nguyễn', caseCode:'LST-0005',
  occurredAt:'2026-05-11T17:05:00Z', createdAt:'2026-05-11T18:05:00Z',
  categoryName:'Giấy tờ', categoryCode:'DOCUMENTS_CARDS', zoneName:'Thư viện', zoneCode:'LIBRARY',
  isOwner:false, canSubmitClaim:false, publicDescription:'Gần phòng đọc', images:[],
}
const found = {
  ...base, type:'FOUND', status:'UNDER_VERIFICATION', caseCode:'FND-0005', maskedIdentifier:'***044',
  handoverMode:'HELD_BY_FINDER', images:[{id:'1', isBlurred:true,previewUrl:'/blur.webp'}],
}
const ownerDetails = { blurPublicPhoto:true, secretVerificationNote:'Vết xước góc trái' }
function mockApi(item: object, authenticated = false) {
  if (authenticated) document.cookie = 'csrf_token=test; Path=/'
  const request = vi.fn(async (path: string) => {
    if (path === '/health') return Response.json({demoMode:false})
    if (path === '/api/v1/auth/me') return Response.json({role:'USER',fullName:'An Nguyễn',id:'user'})
    if (path === '/api/v1/reports/' + id) return Response.json(item)
    if (path.endsWith('/1/url?variant=orig')) return Response.json({url:'/private.webp',expiresInSeconds:300})
    if (path.endsWith('/1/url?variant=public')) return Response.json({url:'/renewed.webp',expiresInSeconds:900})
    return new Response(null,{status:404})
  })
  vi.stubGlobal('fetch',request)
  return request
}
afterEach(() => {
  cleanup()
  history.replaceState(null,'','/')
  document.cookie = 'csrf_token=; Max-Age=0; Path=/'
  vi.unstubAllGlobals()
})

test('guest opens a lost detail and keeps only public intake fields through login', async () => {
  history.replaceState(null,'','/reports/' + id)
  mockApi(base)
  render(<App />)
  const link = await screen.findByRole('link',{name:'Tôi nhặt được món này'}) as HTMLAnchorElement
  const login = new URL(link.href)
  expect(login.pathname).toBe('/login')
  const target = new URL(login.searchParams.get('next')!,location.origin)
  expect(target.pathname).toBe('/reports/new')
  expect(Object.fromEntries(target.searchParams)).toEqual({
    type:'FOUND', hintLostReportId:id, categoryCode:'DOCUMENTS_CARDS', zoneCode:'LIBRARY',
  })
  expect(screen.getByRole('main').textContent).toContain('12/05/2026')
})

test('signed-in finder skips login and leaves unknown zone empty', async () => {
  mockApi({...base,zoneCode:null,zoneName:null},true)
  render(<ReportDetail id={id} />)
  const link = await screen.findByRole('link',{name:'Tôi nhặt được món này'}) as HTMLAnchorElement
  expect(link.pathname).toBe('/reports/new')
  expect(link.search).not.toContain('zoneCode')
})

test('verification is still available while proof is reviewed without private fields or counts', async () => {
  const request = mockApi({...found, canSubmitClaim:true, ownerDetails, claimCount:6},true)
  render(<ReportDetail id={id} />)
  expect(await screen.findByText(/Món đồ đang có yêu cầu chờ duyệt/)).toBeTruthy()
  expect(screen.queryByText('Xem ảnh gốc của tôi')).toBeNull()
  expect(screen.getByRole('main').textContent).not.toMatch(/Vết xước|6 yêu cầu|UNDER_VERIFICATION/)
  expect(screen.getByText('MSSV ***044')).toBeTruthy()
  const image = screen.getByRole('img')
  fireEvent.error(image)
  await waitFor(() => expect(screen.getByRole('img').getAttribute('src')).toBe('/renewed.webp'))
  expect(request.mock.calls.some(([url]) => url.includes('variant=orig'))).toBe(false)
  fireEvent.click(screen.getByRole('button',{name:'Gửi xác minh'}))
  expect(screen.getByRole('dialog')).toBeTruthy()
})

test('only the owner can reveal and hide the original and cannot edit a locked report', async () => {
  mockApi({...found, isOwner:true,ownerDetails},true)
  render(<ReportDetail id={id} />)
  const toggle = await screen.findByRole('button',{name:'Xem ảnh gốc của tôi'})
  expect(screen.getByRole('img').getAttribute('src')).toBe('/blur.webp')
  fireEvent.click(toggle)
  await waitFor(() => expect(screen.getByRole('img').getAttribute('src')).toBe('/private.webp'))
  fireEvent.click(screen.getByRole('button',{name:'Ẩn ảnh gốc'}))
  expect(screen.getByRole('img').getAttribute('src')).toBe('/blur.webp')
  expect(screen.queryByText('Đóng tin')).toBeNull()
  expect(screen.queryByText('Sửa')).toBeNull()
  expect(screen.queryByText('Gửi xác minh')).toBeNull()
  fireEvent.click(screen.getByText('Thông tin riêng của bạn'))
  expect(screen.getByText(ownerDetails.secretVerificationNote)).toBeTruthy()
})

test('resolved reports do not invite new claims or linked reports', async () => {
  mockApi({...found,status:'RESOLVED'},true)
  render(<ReportDetail id={id} />)
  await screen.findByText(found.title)
  expect(screen.queryByText(/Gửi xác minh|Tôi nhặt được món này|Xem ảnh gốc/)).toBeNull()
})

test('hiding the original while its URL is pending keeps the public preview', async () => {
  const request = mockApi({...found, isOwner:true,ownerDetails},true)
  render(<ReportDetail id={id} />)
  const show = await screen.findByRole('button',{name:'Xem ảnh gốc của tôi'})
  let resolve!: (response: Response) => void
  const pending = new Promise<Response>(done => {resolve = done})
  request.mockReturnValueOnce(pending)
  fireEvent.click(show)
  fireEvent.click(screen.getByRole('button',{name:'Ẩn ảnh gốc'}))
  resolve(Response.json({url:'/private.webp',expiresInSeconds:300}))
  await pending
  expect(screen.getByRole('img').getAttribute('src')).toBe('/blur.webp')
})

test('the lost owner confirms a resolution and the report becomes read-only', async () => {
  const item = {...base,isOwner:true,ownerDetails:{blurPublicPhoto:false}}
  const request = mockApi(item,true)
  render(<ReportDetail id={id} />)
  fireEvent.click(await screen.findByRole('button',{name:'Đã tìm thấy đồ'}))
  request.mockResolvedValueOnce(Response.json({...item,status:'RESOLVED'}))
  fireEvent.click(screen.getByRole('button',{name:'Xác nhận'}))
  await waitFor(() => expect(screen.queryByRole('button',{name:'Đóng tin'})).toBeNull())
  expect(request).toHaveBeenCalledWith('/api/v1/reports/' + id + '/close',
    expect.objectContaining({method:'POST',body:JSON.stringify({resolution:'RESOLVED'})}))
  expect(screen.queryByRole('link',{name:'Sửa'})).toBeNull()
})

test('matching opens the preparation step with the selected lost report without submitting', async () => {
  const lostId = '626dccdc-c44e-4915-a4af-256ffe72de6c'
  history.replaceState(null,'','/reports/' + id + '?foundReportId=' + id + '&lostReportId=' + lostId)
  mockApi({ ...found,canSubmitClaim:true },true)
  render(<ReportDetail id={id} />)
  const dialog = await screen.findByRole('dialog')
  expect(dialog.querySelector('a')?.getAttribute('href')).toBe('/reports/' + lostId)
})
