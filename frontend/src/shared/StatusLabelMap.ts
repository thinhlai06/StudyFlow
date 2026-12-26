export const StatusLabelMap = {
  report: {
    OPEN: 'Đang mở', UNDER_VERIFICATION: 'Đang xác minh', AWAITING_HANDOVER: 'Chờ bàn giao',
    RESOLVED: 'Đã trao trả', CLOSED: 'Đã đóng', REMOVED: 'Đã gỡ bỏ',
  },
  claim: {
    PENDING: 'Chờ duyệt', NEED_MORE_INFO: 'Chờ bổ sung bằng chứng', ON_HOLD: 'Tạm giữ',
    APPROVED: 'Đã phê duyệt — Chờ nhận đồ', HANDED_OVER: 'Đã trao trả thành công',
    REJECTED: 'Không được duyệt', REVOKED: 'Đã thu hồi phê duyệt', WITHDRAWN: 'Đã rút yêu cầu',
    AUTO_CLOSED: 'Đóng tự động', CANCELLED: 'Đã hủy',
  },
  audit: {
    APPROVE_CLAIM: 'Phê duyệt yêu cầu nhận đồ', REQUEST_MORE_INFO: 'Yêu cầu bổ sung bằng chứng',
    REJECT_CLAIM: 'Từ chối yêu cầu nhận đồ', REVOKE_APPROVAL: 'Thu hồi phê duyệt',
    CONFIRM_HANDOVER: 'Xác nhận bàn giao hoàn tất', REMOVE_REPORT: 'Gỡ báo cáo vi phạm',
    EXPIRE_REPORTS_CRON: 'Hệ thống tự đóng tin quá hạn 30 ngày',
  },
  role: { USER: 'Sinh viên/Cán bộ', MODERATOR: 'Kiểm duyệt viên', SYSTEM: 'Hệ thống' },
  handover: { DROPPED_AT_DESK: 'Gửi tại Quầy CTSV', HELD_BY_FINDER: 'Người nhặt tạm giữ' },
  match: { HIGH: 'Khớp rất cao', MEDIUM: 'Khớp khá cao', POSSIBLE: 'Có thể trùng khớp' },
  tab: {
    PENDING_REVIEW: 'Chờ duyệt', NEED_MORE_INFO: 'Chờ bổ sung',
    AWAITING_HANDOVER: 'Chờ bàn giao', COMPLETED: 'Đã hoàn tất',
  },
} as const

export type ReportStatus = keyof typeof StatusLabelMap.report
export function reportLabel(status: ReportStatus, type: 'FOUND' | 'LOST') {
  if (type === 'LOST' && status === 'RESOLVED') return 'Đã tìm thấy'
  return StatusLabelMap.report[status]
}
