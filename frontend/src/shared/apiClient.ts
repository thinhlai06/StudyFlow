type Round = { renewal?: Promise<Response> }
let round: Round = {}
let signedOut = false
let waiting = 0
let slow = false
let timer: number | undefined
const listeners = new Set<() => void>()
export const csrf = () => document.cookie.split('; ').find(item => item.startsWith('csrf_token='))?.slice(11)
export const expired = () => signedOut
export const slowRequest = () => slow
export function subscribe(callback: () => void) {
  listeners.add(callback)
  return () => { listeners.delete(callback) }
}
function update() { listeners.forEach(listener => listener()) }

export function loginTarget(path: string, search: string) {
  return /^\/(?:me|matches|moderation|reports\/new|reports\/[^/]+\/edit)(?:\/|$)/.test(path)
    ? '/login?next=' + encodeURIComponent(path + search) : null
}

export class SessionEnded extends Error {}
function endSession(): never {
  if (!signedOut) {
    signedOut = true
    document.cookie = 'csrf_token=; Max-Age=0; Path=/'
    update()
    const target = loginTarget(location.pathname, location.search)
    if (target) location.replace(target)
  }
  throw new SessionEnded('Phiên đăng nhập đã hết hạn.')
}

async function renew(batch: Round) {
  try {
    const response = await fetch('/api/v1/auth/refresh', {
      method: 'POST', headers: { 'X-CSRF-Token': csrf() ?? '' },
    })
    if (response.status === 401) return endSession()
    if (!response.ok) throw new Error('Chưa thể làm mới phiên đăng nhập.')
    signedOut = false
    return response
  } finally {
    if (round === batch) round = {}
  }
}

// Keep the original round alive for late responses, even after the next round starts.
export async function apiClient(path: string, init: RequestInit = {}): Promise<Response> {
  if (!path.startsWith('/api/v1/')) throw new Error('Đường dẫn không hợp lệ.')
  const batch = round
  const direct = /^\/api\/v1\/auth\/(login|register|refresh|logout)$/.test(path)
  const send = () => {
    if (!init.method || /^(GET|HEAD)$/i.test(init.method) || direct) return fetch(path, init)
    const headers = new Headers(init.headers)
    headers.set('X-CSRF-Token', csrf() ?? '')
    return fetch(path, { ...init, headers })
  }
  if (waiting++ === 0) timer = window.setTimeout(() => { slow = true; update() }, 4000)
  try {
    const response = await send()
    if (response.status !== 401 || direct) return response
    if (!csrf() && !batch.renewal) return endSession()
    const fresh = await (batch.renewal ??= renew(batch))
    init.signal?.throwIfAborted()
    if (path === '/api/v1/auth/me') return fresh.clone()
    const replay = await send()
    if (replay.status === 401) return endSession()
    return replay
  } finally {
    if (--waiting === 0) {
      window.clearTimeout(timer)
      if (slow) { slow = false; update() }
    }
  }
}
