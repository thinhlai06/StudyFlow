import { apiClient, csrf, SessionEnded } from '../../shared/apiClient'

export type Profile = {
  id: string
  email: string
  fullName: string
  role: 'USER' | 'MODERATOR'
  createdAt: string
}

const root = '/api/v1/auth/'
let pending: Promise<Profile | null> | undefined

export function session() {
  if (!pending) pending = loadSession().finally(() => { pending = undefined })
  return pending
}

async function loadSession(): Promise<Profile | null> {
  if (!csrf()) return null
  try {
    const response = await apiClient(root + 'me')
    if (!response.ok) throw new Error('Chưa thể kiểm tra phiên đăng nhập.')
    return response.json()
  } catch (error) {
    if (error instanceof SessionEnded) return null
    throw error
  }
}

export async function signOut() {
  const response = await apiClient(root + 'logout', {
    method: 'POST', headers: { 'X-CSRF-Token': csrf() ?? '' },
  })
  if (!response.ok && response.status !== 401) throw new Error('Chưa thể đăng xuất. Vui lòng thử lại.')
}

export async function submitCredentials(register: boolean, fields: FormData) {
  const response = await apiClient(root + (register ? 'register' : 'login'), {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(Object.fromEntries(fields)),
  })
  if (response.ok) return
  const delay = Number(response.headers.get('Retry-After')) || 60
  const messages: Record<number, string> = {
    400: 'Kiểm tra lại họ tên, địa chỉ email và độ dài mật khẩu.',
    401: 'Email hoặc mật khẩu chưa đúng. Vui lòng thử lại.',
    403: 'Không thể xác nhận nguồn đăng nhập. Hãy mở lại trang CampusFind.',
    409: 'Email này đã được đăng ký. Hãy đăng nhập để tiếp tục.',
    429: 'Bạn đã thử nhiều lần. Vui lòng chờ ' + delay + ' giây rồi thử lại.',
  }
  throw new Error(messages[response.status] ?? 'Dịch vụ đang bận. Vui lòng thử lại sau.')
}

export function returnPath(search: string): string {
  const next = new URLSearchParams(search).get('next')
  if (!next?.startsWith('/') || /^\/[/\\]/.test(next)) return ''
  try {
    const url = new URL(next, location.origin)
    if (url.origin !== location.origin || /^\/(?:api|login|register)(?:\/|$)/.test(url.pathname)
      || url.pathname.startsWith('//')) return ''
    return url.pathname + url.search + url.hash
  } catch {
    return ''
  }
}
