import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from '../../app/App'

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  history.replaceState({}, '', '/')
})

function open(path: string, demo = false) {
  history.replaceState({}, '', path)
  const request = vi.fn().mockResolvedValueOnce(Response.json({ demoMode: demo }))
  vi.stubGlobal('fetch', request)
  render(<App />)
  return request
}

test('demo offers only a sample student and keeps the report context', async () => {
  open('/login?next=/reports/123', true)
  const fill = await screen.findByRole('button', { name: /sinh viên mẫu/i })
  fireEvent.click(fill)
  expect((screen.getByLabelText('Email') as HTMLInputElement).value).toBe('student1@campusfind.local')
  expect((screen.getByLabelText('Mật khẩu') as HTMLInputElement).value).toBe('')
  expect(screen.queryByText(/kiểm duyệt viên/i)).toBeNull()
  const link = screen.getByRole('link', { name: 'Đăng ký' }) as HTMLAnchorElement
  expect(new URL(link.href).searchParams.get('next')).toBe('/reports/123')
})

test('registration ignores external destinations and recovers from duplicate email', async () => {
  const request = open('/register?next=//other.test')
  request.mockResolvedValueOnce(Response.json({}, { status: 409 }))
  const link = screen.getByRole('link', { name: 'Đăng nhập' }) as HTMLAnchorElement
  expect(link.search).toBe('')
  fireEvent.change(screen.getByLabelText('Họ và tên'), { target: { value: 'Hà Nguyễn' } })
  fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'test@campus.test' } })
  fireEvent.change(screen.getByLabelText('Mật khẩu'), { target: { value: 'test-only-input' } })
  fireEvent.click(screen.getByRole('button', { name: /Tạo tài khoản/ }))
  await waitFor(() => expect(screen.getByRole('alert').textContent).toMatch(/đã được đăng ký/i))
  expect(screen.queryByRole('button', { name: /sinh viên mẫu/i })).toBeNull()
})

test('login handles rate limiting and reveals password only on request', async () => {
  const request = open('/login')
  request.mockResolvedValueOnce(Response.json({}, { status: 429, headers: { 'Retry-After': '12' } }))
  const field = screen.getByLabelText('Mật khẩu') as HTMLInputElement
  fireEvent.click(screen.getByRole('button', { name: 'Hiện mật khẩu' }))
  expect(field.type).toBe('text')
  fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'test@campus.test' } })
  fireEvent.change(field, { target: { value: 'test-only-input' } })
  fireEvent.click(screen.getByRole('button', { name: 'Đăng nhập' }))
  await waitFor(() => expect(screen.getByRole('alert').textContent).toContain('12 giây'))
})

test('keeps account visible with Vietnamese feedback when logout goes offline', async () => {
  document.cookie = 'csrf_token=local-test; Path=/'
  const request = vi.fn(async (path: string) => {
    if (path === '/api/v1/auth/me') return Response.json({ fullName: 'An Nguyễn' })
    if (path === '/api/v1/auth/logout') throw new TypeError('Failed to fetch')
    if (path === '/api/v1/reports') return Response.json({
      items: [], meta: { page: 1, pageSize: 20, totalItems: 0, totalPages: 0 },
    })
    if (path === '/api/v1/catalog/categories') return Response.json([{ code: 'KEYS', name: 'Chìa khóa' }])
    if (path === '/api/v1/catalog/zones') return Response.json([{ code: 'DORM', name: 'Ký túc xá', adjacentZoneCodes: [] }])
    throw new Error('Unexpected request')
  })
  vi.stubGlobal('fetch', request)
  try {
    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Đăng xuất' }))
    expect((await screen.findByRole('alert')).textContent).toMatch(/Chưa thể đăng xuất/)
    expect(request).toHaveBeenCalledWith('/api/v1/auth/logout', expect.objectContaining({ method: 'POST' }))
    expect(screen.getByText('An Nguyễn')).toBeTruthy()
  } finally {
    document.cookie = 'csrf_token=; Max-Age=0; Path=/'
  }
})

test('shares one profile refresh across concurrent session requests', async () => {
  const { session } = await import('./client')
  document.cookie = 'csrf_token=local-test; Path=/'
  const request = vi.fn().mockResolvedValueOnce(new Response(null, { status: 401 }))
    .mockResolvedValueOnce(Response.json({ fullName: 'Lan Hà' }))
  vi.stubGlobal('fetch', request)
  try {
    const profiles = await Promise.all([session(), session()])
    expect(profiles.map(user => user?.fullName)).toEqual(['Lan Hà', 'Lan Hà'])
    expect(request).toHaveBeenCalledTimes(2)
    expect(request).toHaveBeenLastCalledWith('/api/v1/auth/refresh', {
      method: 'POST', headers: { 'X-CSRF-Token': 'local-test' },
    })
  } finally {
    document.cookie = 'csrf_token=; Max-Age=0; Path=/'
  }
})
