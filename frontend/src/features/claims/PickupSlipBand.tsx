import { useEffect, useState } from 'react'
import { Copy, TicketCheck } from 'lucide-react'
import { NoticeBanner } from '../../shared/components'
import { vietnamTime } from '../reports/reportClient'

export type PickupSlip = {
  handoverCode: string
  handoverExpiresAt: string
} & (
  | {handoverMode: 'DROPPED_AT_DESK', deskName: string}
  | {handoverMode: 'HELD_BY_FINDER', finderDisplayName: string, finderContactInfo: string, preferredMeetupNote: string | null}
)

export function PickupSlipBand({slip,locked}: {slip:PickupSlip,locked:boolean}) {
  const [message,setMessage] = useState('')
  const deadline = Date.parse(slip.handoverExpiresAt)
  const [expired,setExpired] = useState(() => Date.now() > deadline)
  useEffect(() => {
    const check = () => setExpired(Date.now() > deadline)
    const timer = window.setTimeout(check,Math.min(2_147_483_647,Math.max(0,deadline-Date.now()+1)))
    window.addEventListener('focus',check)
    return () => { window.clearTimeout(timer); window.removeEventListener('focus',check) }
  },[deadline])
  const code = slip.handoverCode
  const [date,time] = vietnamTime(slip.handoverExpiresAt).split('T')
  async function copy() {
    if (Date.now() > deadline) return setExpired(true)
    try {
      await navigator.clipboard.writeText(code)
      setMessage('Đã sao chép mã')
    } catch { setMessage('Không thể sao chép. Bạn có thể chọn mã và sao chép thủ công.') }
  }
  return <>
    <section className="pickup-slip" aria-label="Phiếu nhận đồ">
      <h3><TicketCheck size={20} aria-hidden="true" />Phiếu nhận đồ</h3>
      {slip.handoverMode === 'DROPPED_AT_DESK'
        ? <><strong>{slip.deskName}</strong><span>Mang theo thẻ sinh viên khi đến quầy.</span></>
        : <><strong>{slip.finderDisplayName}</strong><span>{slip.finderContactInfo}</span>
          {slip.preferredMeetupNote && <span>{slip.preferredMeetupNote}</span>}</>}
      <time dateTime={slip.handoverExpiresAt}>Hạn nhận · {time} ngày {date.split('-').reverse().join('/')}</time>
      {!locked && !expired && <>
        <div className="pickup-code">
          <code>{code.slice(0,3)} {code.slice(3)}</code>
          <button type="button" className="proof-link" onClick={copy}>
            <Copy size={16} aria-hidden="true" />Sao chép mã
          </button>
        </div>
        {message && <span role="status">{message}</span>}
      </>}
    </section>
    <NoticeBanner tone="rust">{locked || expired
      ? (locked ? 'Mã đã bị khóa.' : 'Mã đã hết hạn.') + ' Hãy liên hệ kiểm duyệt viên để xét lại yêu cầu.'
      : 'Chỉ đưa mã khi gặp trực tiếp và đã kiểm tra món đồ. Không gửi mã qua Zalo hay tin nhắn.'}</NoticeBanner>
  </>
}
