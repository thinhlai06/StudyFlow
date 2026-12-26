import { apiClient } from '../../shared/apiClient'
import { StatusLabelMap, type ReportStatus } from '../../shared/StatusLabelMap'
import { vietnamTime } from '../reports/reportClient'

type Handover = keyof typeof StatusLabelMap.handover
export type Tab = keyof typeof StatusLabelMap.tab
export type Decision = 'request-info' | 'reject'
export type Entry = {
  id: string, actorName: string, action: keyof typeof StatusLabelMap.audit,
  targetSummary: string, reason?: string, createdAt: string
}
type ReportFields = {
  status: ReportStatus, title: string, categoryName: string, caseCode: string, isSensitiveCategory: boolean,
  handoverMode: Handover, zoneName?: string
}
export type Queue = {
  items: (ReportFields & {
    foundReportId: string, pendingClaimCount: number, totalClaimCount: number, isOverdue: boolean,
    approvedClaimantName?: string, handoverExpiresAt?: string, oldestWaitingAt?: string
  })[],
  meta: { page: number, totalItems: number, totalPages: number }
}
export type Dossier = {
  handoverAttempts: number, handoverExpiresAt?: string | null,
  id: string, status: keyof typeof StatusLabelMap.claim, claimantName: string, claimantEmail: string,
  claimantPastRejections: number, claimantAccountCreatedAt: string, createdAt: string,
  evidencePhotos: {id: string, presignedUrl: string}[], moderatorNote?: string,
  linkedLostCreatedBeforeFound: boolean, linkedLostTitle?: string, linkedLostCaseCode?: string,
  linkedLostReportId?: string, linkedLostPrivateProofNote?: string,
  linkedMatchBreakdown?: {totalScore: number, imageScore: number | null, textScore: number, contextScore: number},
  poachingAlert?: {message: string, conflictingLostCaseCode: string, conflictingLostReportId: string, matchScore: number},
  qaHistory: {kind: 'INITIAL_PROOF' | 'QUESTION' | 'SUPPLEMENT', content: string, createdAt: string}[]
}
export type Case = ReportFields & {
  id: string, claims: Dossier[], images: {id: string, origUrl: string}[], auditLogCount: number,
  occurredAt: string, publicDescription?: string, deskName?: string, deskLockerDetail?: string,
  finderName: string, finderEmail: string, finderContactInfo?: string, preferredMeetupNote?: string,
  secretVerificationNote?: string, maskedIdentifier?: string
}

export function localTime(value: string) {
  const time = vietnamTime(value)
  return time.slice(11) + ' · ' + time.slice(0,10).split('-').reverse().join('/')
}

class RequestError extends Error {}
export const failure = (e: unknown) => e instanceof RequestError ? e.message : 'Chưa thể kết nối. Hãy thử lại.'

export async function review<T>(path: string, data?: object): Promise<T> {
  const response = await apiClient('/api/v1/moderation/' + path, {
    cache: 'no-store',
    ...(data && {method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify(data)}),
  })
  if (response.ok) return response.json()
  const problems: Record<number,string> = {
    400: 'Nội dung cần từ 10 đến 1000 ký tự.',
    403: 'Bạn không có quyền kiểm duyệt hồ sơ này.',
    404: 'Không tìm thấy hồ sơ.',
    409: 'Hồ sơ đã thay đổi. Hãy tải lại trước khi tiếp tục.',
  }
  throw new RequestError(problems[response.status] ?? 'Chưa thể xử lý hồ sơ. Hãy thử lại.')
}
