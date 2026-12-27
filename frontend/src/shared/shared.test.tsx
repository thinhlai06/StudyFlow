import { act, cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { apiClient, expired, loginTarget } from './apiClient'
import { Navigation } from './AppShell'
import { BlurredPrivacyImage, ChainOfCustodyStrip, ColdStartBanner } from './components'
import { StatusLabelMap, reportLabel } from './StatusLabelMap'
import { PiiGuardTextarea } from '../features/reports/LostReport'

afterEach(() => {
  cleanup()
  document.cookie = 'csrf_token=; Max-Age=0; Path=/'
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

test('daylight palette and keyboard affordances', async () => {
  const {readFileSync} = await import('node:fs' as string)
  const tokens: string = readFileSync('src/shared/styles/tokens.css', 'utf8')
  for (const color of ['#172554', '#F9F8F5', '#5F6778', '#0F766E', '#B91C1C', '#92400E']) {
    expect(tokens).toContain(color)
  }
  for (const term of ['--cf-indigo-ink-2', '--cf-font-sans', '--cf-font-mono',
    '::selection', 'caret-color', ':focus-visible', 'prefers-reduced-motion']) expect(tokens).toContain(term)
})

test('account control includes the displayed name and remains named without it', () => {
  const { rerender } = render(<Navigation role="USER" name="An Nguyễn" />)
  expect(screen.getByRole('button', {name:'Tài khoản An Nguyễn'})).toBeTruthy()
  rerender(<Navigation role="MODERATOR" />)
  expect(screen.getByRole('button', {name:'Tài khoản'})).toBeTruthy()
})

test('role specific destinations and no guest notifications', () => {
  const { rerender } = render(<Navigation />)
  expect(screen.getByText('Đăng tin').closest('a')?.search).toBe('?next=%2Freports%2Fnew')
  expect(screen.queryByLabelText('Thông báo')).toBeNull()
  rerender(<Navigation role="USER" />)
  expect(screen.getAllByText('Gợi ý khớp')[0].closest('a')?.pathname).toBe('/matches')
  expect(screen.queryByText('Tổng quan')).toBeNull()
  rerender(<Navigation role="MODERATOR" />)
  expect(screen.getAllByText('Tổng quan')[0].closest('a')?.pathname).toBe('/moderation/dashboard')
  expect(screen.getByText('Bàn giao').closest('a')?.search).toBe('?tab=AWAITING_HANDOVER')
  expect(screen.queryByText('Gợi ý khớp')).toBeNull()
})

test('slow request shows retry after four seconds and recovers', async () => {
  vi.useFakeTimers()
  let resolve!: (response: Response) => void
  const promise = new Promise<Response>(done => { resolve = done })
  vi.stubGlobal('fetch', () => promise)
  render(<ColdStartBanner />)
  let pending!: Promise<Response>
  act(() => {pending = apiClient('/api/v1/catalog/zones')})
  act(() => vi.advanceTimersByTime(3999))
  expect(screen.queryByText('Thử lại')).toBeNull()
  act(() => vi.advanceTimersByTime(1))
  expect(screen.getByText('Thử lại')).toBeTruthy()
  await act(async () => {resolve(Response.json([])); await pending})
  expect(screen.queryByText('Thử lại')).toBeNull()
})

test.each([200, 401])('two requests share one refresh returning %i', async status => {
  document.cookie = 'csrf_token=one; Path=/'
  const counts = new Map<string, number>()
  const request = vi.fn(async (path: string, init?: RequestInit) => {
    const n = counts.get(path) ?? 0
    counts.set(path, n + 1)
    if (path.endsWith('/refresh')) {
      expect(init).toEqual({ method: 'POST', headers: { 'X-CSRF-Token': 'one' } })
      if (status === 200) document.cookie = 'csrf_token=two; Path=/'
      return Response.json({}, { status })
    }
    if (init?.method === 'PATCH') expect(new Headers(init.headers).get('X-CSRF-Token')).toBe(n ? 'two' : 'one')
    return Response.json({}, { status: n ? 200 : 401 })
  })
  vi.stubGlobal('fetch', request)
  const responses = await Promise.allSettled([
    apiClient('/api/v1/me/reports'), apiClient('/api/v1/reports/1', { method: 'PATCH', body: '{}' }),
  ])
  expect(responses.map(r => r.status)).toEqual(Array(2).fill(status === 200 ? 'fulfilled' : 'rejected'))
  expect(counts.get('/api/v1/auth/refresh')).toBe(1)
  expect(request).toHaveBeenCalledTimes(status === 200 ? 5 : 3)
  if (status === 401) {
    expect(expired()).toBe(true)
    expect(loginTarget('/me', '?p=1')).toBe('/login?next=%2Fme%3Fp%3D1')
    expect(loginTarget('/', '')).toBeNull()
  }
})

test('late 401 does not rotate twice, replayed 401 never loops', async () => {
  document.cookie = 'csrf_token=late; Path=/'
  let release!: (r: Response) => void
  const delayed = new Promise<Response>(resolve => { release = resolve })
  const denied = () => new Response(null, { status: 401 })
  const request = vi.fn().mockReturnValueOnce(delayed).mockResolvedValueOnce(denied())
    .mockResolvedValueOnce(Response.json({})).mockResolvedValueOnce(Response.json([])).mockResolvedValueOnce(denied())
  vi.stubGlobal('fetch', request)
  const first = apiClient('/api/v1/me/reports')
  expect((await apiClient('/api/v1/me/claims')).ok).toBe(true)
  release(denied())
  await expect(first).rejects.toThrow()
  expect(request).toHaveBeenCalledTimes(5)
})

test('seven label groups cover all values, preserving context', () => {
  const groups = [
    'OPEN UNDER_VERIFICATION AWAITING_HANDOVER RESOLVED CLOSED REMOVED',
    'PENDING NEED_MORE_INFO ON_HOLD APPROVED HANDED_OVER REJECTED REVOKED WITHDRAWN AUTO_CLOSED CANCELLED',
    'APPROVE_CLAIM REQUEST_MORE_INFO REJECT_CLAIM REVOKE_APPROVAL CONFIRM_HANDOVER REMOVE_REPORT EXPIRE_REPORTS_CRON',
    'USER MODERATOR SYSTEM', 'DROPPED_AT_DESK HELD_BY_FINDER', 'HIGH MEDIUM POSSIBLE',
    'PENDING_REVIEW NEED_MORE_INFO AWAITING_HANDOVER COMPLETED',
  ]
  const map = StatusLabelMap
  const labels = [map.report, map.claim, map.audit, map.role, map.handover, map.match, map.tab]
  labels.forEach((group, i) => {
    expect(Object.keys(group).sort()).toEqual(groups[i].split(' ').sort())
    for (const value of Object.values(group)) expect(value).toMatch(/[À-ỹ]/)
  })
  expect(reportLabel('RESOLVED', 'LOST')).toBe('Đã tìm thấy')
  expect(reportLabel('RESOLVED', 'FOUND')).toBe('Đã trao trả')
  expect(map.tab.NEED_MORE_INFO).not.toBe(map.claim.NEED_MORE_INFO)
})

test('custody progression changes with item type and terminal status', () => {
  const {rerender} = render(<ChainOfCustodyStrip type="LOST" status="OPEN" />)
  expect(screen.getAllByRole('listitem')).toHaveLength(2)
  rerender(<ChainOfCustodyStrip type="FOUND" status="UNDER_VERIFICATION" mode="DROPPED_AT_DESK" />)
  expect(screen.getByText('Đối chiếu').getAttribute('aria-current')).toBe('step')
  expect(screen.getByText('Tiếp nhận quầy')).toBeTruthy()
  rerender(<ChainOfCustodyStrip type="FOUND" status="OPEN" mode="HELD_BY_FINDER" />)
  expect(screen.getByText('Người nhặt tạm giữ')).toBeTruthy()
  rerender(<ChainOfCustodyStrip type="FOUND" status="REMOVED" />)
  expect(screen.getByText('Đã gỡ bỏ')).toBeTruthy()
  expect(screen.queryByRole('list')).toBeNull()
})

test('private preview retries once then offers manual recovery', async () => {
  const renew = vi.fn().mockResolvedValueOnce('second').mockResolvedValueOnce('third')
  render(<BlurredPrivacyImage previewUrl="first" isBlurred alt="Thẻ" renew={renew} />)
  expect(screen.getByText('Đã che mờ')).toBeTruthy()
  fireEvent.error(screen.getByRole('img'))
  await act(async () => {})
  expect(screen.getByRole('img').getAttribute('src')).toBe('second')
  fireEvent.error(screen.getByRole('img'))
  expect(renew).toHaveBeenCalledTimes(1)
  fireEvent.click(screen.getByText('Tải lại'))
  await act(async () => {})
  expect(screen.getByRole('img').getAttribute('src')).toBe('third')
})

test('public text flags common personal identification labels', () => {
  render(<PiiGuardTextarea initial="" />)
  for (const value of ['MSSV', 'cccd', 'CMND', 'StK']) {
    fireEvent.change(screen.getByRole('textbox'), {target:{value}})
    expect(screen.getByRole('checkbox')).toBeTruthy()
  }
})

test('failed credentials never refresh even with a CSRF cookie', async () => {
  document.cookie = 'csrf_token=signin; Path=/'
  const request = vi.fn().mockResolvedValueOnce(new Response(null, {status: 401}))
  vi.stubGlobal('fetch', request)
  expect((await apiClient('/api/v1/auth/login', {method:'POST'})).status).toBe(401)
  expect(request).toHaveBeenCalledTimes(1)
})

test('a network error does not turn a session into a logout', async () => {
  document.cookie = 'csrf_token=network; Path=/'
  const request = vi.fn().mockResolvedValueOnce(new Response(null, {status:401}))
    .mockRejectedValueOnce(new TypeError('offline'))
  vi.stubGlobal('fetch', request)
  await expect(apiClient('/api/v1/me/reports')).rejects.toThrow('offline')
  expect(document.cookie).toContain('csrf_token=network')
  expect(request).toHaveBeenCalledTimes(2)
})
