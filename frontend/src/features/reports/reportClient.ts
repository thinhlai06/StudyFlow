import type { ReportStatus, StatusLabelMap } from '../../shared/StatusLabelMap'
import { apiClient } from '../../shared/apiClient'

export type Photo = { id: string, previewUrl: string, isBlurred: boolean }
export type Report = {
  id: string
  caseCode: string
  status: string
  categoryCode: string
  title: string
  publicDescription: string
  occurredAt: string
  zoneCode: string | null
  images: Photo[]
  isOwner: boolean
  type: string
  maskedIdentifier?: string | null
  handoverMode?: string | null
  ownerDetails?: {
    privateProofNote?: string | null
    blurPublicPhoto: boolean
    secretVerificationNote?: string | null
    deskName?: string | null
    deskLockerDetail?: string | null
    finderContactInfo?: string | null
    preferredMeetupNote?: string | null
  }
}

export type Detail = Report & {
  type: 'LOST' | 'FOUND'
  status: ReportStatus
  zoneName: string | null
  categoryName: string
  canSubmitClaim: boolean
  handoverMode: keyof typeof StatusLabelMap.handover | null
}

export async function photoUrl(id: string, imageId: string, variant: 'public' | 'orig'): Promise<string> {
  const response = await apiClient('/api/v1/reports/' + id + '/images/' + imageId + '/url?variant=' + variant)
  if (!response.ok) throw new Error('Chưa thể tải ảnh. Vui lòng thử lại.')
  return (await response.json()).url
}

export function vietnamTime(instant: string) {
  return new Date(Date.parse(instant) + 7 * 3600000).toISOString().slice(0, 16)
}

export async function reportRequest(path: string, method = 'GET', body?: FormData | object): Promise<Detail> {
  const headers = new Headers()
  if (body && !(body instanceof FormData)) headers.set('Content-Type', 'application/json')
  const response = await apiClient('/api/v1/reports' + path, {
    method, headers, body: body instanceof FormData ? body : JSON.stringify(body),
  })
  if (response.ok) return response.json()
  const problem = await response.json().catch(() => ({}))
  if (problem.code === 'OPEN_REPORT_LIMIT') throw new Error('Bạn đang có 10 tin mở. Hãy đóng tin không còn cần thiết.')
  const reasons: Record<string, string> = {
    INVALID_FOUND: 'Kiểm tra mã đã che, ghi chú bí mật và các chuỗi số trong phần công khai.',
    DESK_REQUIRED: 'Hãy nhập tên quầy nhận đồ.',
    CONTACT_REQUIRED: 'Hãy nhập thông tin liên hệ.',
    HANDOVER_REQUIRED: 'Hãy chọn nơi giữ đồ.',
    SELF_HINT: 'Bạn không thể gợi ý cho tin của chính mình.',
    INVALID_LOST_HINT: 'Tin báo mất không còn mở. Hãy kiểm tra lại tin gốc.',
  }
  if (Object.hasOwn(reasons, problem.code)) throw new Error(reasons[problem.code])
  const wait = Math.ceil(Number(response.headers.get('Retry-After')) / 60)
  const errors: Record<number, string> = {
    400: 'Kiểm tra định dạng và số ảnh. Mỗi tin có tối đa 3 ảnh.',
    401: 'Phiên đã hết hạn. Vui lòng đăng nhập lại.',
    403: 'Bạn không có quyền chỉnh sửa tin này.',
    404: 'Không tìm thấy tin hoặc ảnh này.',
    409: 'Tin đã được cập nhật hoặc đóng. Hãy tải lại trang.',
    422: 'Kiểm tra lại danh mục, tiêu đề và thời điểm xảy ra.',
    429: 'Đã đạt giới hạn đăng tin hoặc tải ảnh.' + (wait ? ' Thử lại sau ' + wait + ' phút.' : ''),
  }
  throw new Error(errors[response.status] ?? (method === 'GET' ? 'Chưa tải được tin. Vui lòng thử lại.' : 'Chưa lưu được thay đổi. Vui lòng thử lại.'))
}

export async function compressPhoto(file: File): Promise<File> {
  if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
    throw new Error('Vui lòng chọn ảnh JPEG, PNG hoặc WebP.')
  }
  const bitmap = await createImageBitmap(file).catch(() => {
    throw new Error('Không đọc được ảnh. Hãy chọn tệp khác.')
  })
  try {
    const canvas = document.createElement('canvas')
    const longest = Math.max(bitmap.width, bitmap.height)
    for (const edge of [1280, 960, 720, 480]) {
      const scale = Math.min(1, edge / longest)
      canvas.width = Math.max(1, Math.round(bitmap.width * scale))
      canvas.height = Math.max(1, Math.round(bitmap.height * scale))
      const ctx = canvas.getContext('2d')
      if (!ctx) break
      ctx.drawImage(bitmap, 0, 0, canvas.width, canvas.height)
      const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/webp', 0.82))
      if (blob && blob.size < 600000) return new File([blob], 'photo.webp', { type: blob.type })
    }
    throw new Error('Không nén được ảnh. Vui lòng chọn ảnh nhỏ hơn.')
  } finally {
    bitmap.close()
  }
}
