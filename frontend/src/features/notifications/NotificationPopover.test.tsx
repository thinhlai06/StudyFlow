import { act, cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { NotificationPopover } from './NotificationPopover'
import { Navigation } from '../../shared/AppShell'

afterEach(() => {
  cleanup()
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
  vi.useRealTimers()
})

const first = {
  id: '1', type: 'MATCH_FOUND', title: 'Có gợi ý mới', message: 'Xem tin đã khớp',
  targetUrl: '/matches', isRead: false, createdAt: '2026-05-01T17:03:00Z',
}
const data = { items: [first], unreadCount: 12, meta: { page:1, totalPages:2 } }
function connect() {
  const request = vi.fn(async () => Response.json(data))
  vi.stubGlobal('fetch', request)
  return request
}

test('guest makes no inbox requests, hidden tabs pause, focus resumes without duplicates', async () => {
  const request = connect()
  vi.useFakeTimers()
  const state = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden')
  const {rerender, unmount} = render(<Navigation />)
  await act(() => vi.advanceTimersByTimeAsync(60000))
  expect(request).not.toHaveBeenCalled()
  rerender(<NotificationPopover />)
  await act(() => vi.advanceTimersByTimeAsync(60000))
  expect(request).not.toHaveBeenCalled()
  state.mockReturnValue('visible')
  await act(async () => {
    fireEvent(document, new Event('visibilitychange'))
    fireEvent(window, new Event('focus'))
  })
  expect(request).toHaveBeenCalledTimes(1)
  await act(() => vi.advanceTimersByTimeAsync(59999))
  expect(request).toHaveBeenCalledTimes(1)
  await act(() => vi.advanceTimersByTimeAsync(1))
  expect(request).toHaveBeenCalledTimes(2)
  await act(async () => { fireEvent(window, new Event('focus')) })
  expect(request).toHaveBeenCalledTimes(3)
  state.mockReturnValue('hidden')
  fireEvent(document, new Event('visibilitychange'))
  await act(() => vi.advanceTimersByTimeAsync(120000))
  unmount()
  state.mockReturnValue('visible')
  fireEvent(window, new Event('focus'))
  expect(request).toHaveBeenCalledTimes(3)
})

test.each([[1, '1'], [9, '9'], [12, '9+']] as const)(
  'bell includes the visible badge and describes the exact unread count of %i',
  async (unreadCount, badge) => {
    connect().mockResolvedValueOnce(Response.json({...data, unreadCount}))
    render(<NotificationPopover />)
    const bell = await screen.findByRole('button', {
      name:'Thông báo ' + badge, description:unreadCount + ' chưa đọc',
    })
    expect(bell.textContent).toBe(badge)
  },
)

test('opens, marks everything read, paginates, and closes with Escape', async () => {
  const request = connect()
  render(<NotificationPopover />)
  fireEvent.click(await screen.findByText('9+'))
  expect(screen.getByText('Có gợi ý mới')).toBeTruthy()
  expect(screen.getByText(/00:03/)).toBeTruthy()
  request.mockResolvedValueOnce(new Response(null, {status:204}))
  fireEvent.click(screen.getByText('Đánh dấu đã đọc tất cả'))
  await act(async () => {})
  expect(request).toHaveBeenCalledWith('/api/v1/notifications/read-all', expect.objectContaining({method:'POST'}))
  expect(screen.queryByText('9+')).toBeNull()
  request.mockResolvedValueOnce(Response.json({...data, items:[], unreadCount:0, meta:{page:2,totalPages:2}}))
  fireEvent.click(screen.getByLabelText('Trang sau'))
  expect(await screen.findByText('Chưa có thông báo.')).toBeTruthy()
  expect(request).toHaveBeenCalledWith('/api/v1/notifications?page=2&pageSize=20', expect.anything())
  fireEvent.keyDown(document, {key:'Escape'})
  expect(screen.queryByRole('dialog')).toBeNull()
  expect(document.activeElement).toBe(screen.getByLabelText('Thông báo'))
})

test('failed read keeps the popover open and preserves the unread count', async () => {
  const request = connect()
  render(<NotificationPopover />)
  fireEvent.click(await screen.findByText('9+'))
  request.mockResolvedValueOnce(new Response(null, {status:403}))
  fireEvent.click(screen.getByText('Có gợi ý mới'))
  expect(await screen.findByRole('alert')).toBeTruthy()
  expect(request).toHaveBeenLastCalledWith('/api/v1/notifications/1/read', expect.objectContaining({method:'PATCH'}))
  expect(screen.getByText('9+')).toBeTruthy()
})

test('mark all cannot cancel navigation to a slow page', async () => {
  const request = connect()
  render(<NotificationPopover />)
  fireEvent.click(await screen.findByText('9+'))
  let resolvePage!: (value: Response) => void
  request.mockImplementationOnce(() => new Promise<Response>(resolve => { resolvePage = resolve }))
  fireEvent.click(screen.getByLabelText('Trang sau'))
  request.mockResolvedValueOnce(new Response(null, {status:204}))
  fireEvent.click(screen.getByText('Đánh dấu đã đọc tất cả'))
  await act(async () => resolvePage(Response.json({
    ...data, items: [{...first, id:'2', title:'Tin trang sau'}], meta:{page:2,totalPages:2},
  })))
  expect(screen.queryByText('Tin trang sau')).toBeTruthy()
  expect(screen.getByText('9+')).toBeTruthy()
  fireEvent.click(screen.getByText('Đánh dấu đã đọc tất cả'))
  await act(async () => {})
  expect(screen.queryByText('9+')).toBeNull()
})

test('retry of a failed write marks the inbox read', async () => {
  const request = connect()
  render(<NotificationPopover />)
  fireEvent.click(await screen.findByText('9+'))
  request.mockResolvedValueOnce(new Response(null, {status:503}))
  fireEvent.click(screen.getByText('Đánh dấu đã đọc tất cả'))
  await screen.findByRole('alert')
  request.mockResolvedValueOnce(new Response(null, {status:204}))
  fireEvent.click(screen.getByText('Thử lại'))
  await act(async () => {})
  expect(screen.queryByText('9+')).toBeNull()
  expect(screen.queryByRole('alert')).toBeNull()
})


test('expired reports use a clock and Vietnamese copy',async()=>{
  connect().mockResolvedValueOnce(Response.json({...data,items:[{
    ...first,type:'REPORT_EXPIRED',title:'Tin của bạn đã hết hạn',targetUrl:'/me',
  }]}))
  render(<NotificationPopover />)
  fireEvent.click(await screen.findByText('9+'))
  const entry=screen.getByRole('button',{name:/Tin của bạn đã hết hạn/})
  expect(entry.querySelector('.lucide-clock')).toBeTruthy()
  expect(entry.textContent).not.toContain('REPORT_EXPIRED')
})
