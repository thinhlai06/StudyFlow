import { ArrowRight, ClockAlert, LayoutGrid, MapPin, type LucideIcon } from 'lucide-react'
import { Load } from './Workbench'
import './dashboard.css'

type Group = {code: string, name: string, count: number}
type Summary = {
  openReportsCount: number, pendingClaimsCount: number, awaitingHandoverCount: number,
  overdueHandoverCount: number, resolvedReportsCount: number, recoveryRatePercent: number,
  byCategory: Group[], byZone: Group[]
}
const number = (value: number) => value.toLocaleString('vi-VN')
const total = (groups: Group[]) => groups.reduce((sum, group) => sum + group.count, 0)

function Distribution({title, icon:Icon, rows, scale}: {
  title: string, icon: LucideIcon, rows: Group[], scale: number
}) {
  return <table className="summary-chart">
    <caption><span><Icon size={18} aria-hidden="true" />{title}</span>{number(total(rows))} tin</caption>
    <tbody>{rows.map(row => <tr key={row.code}>
      <th scope="row">{row.name}</th>
      <td><span aria-hidden="true"><i style={{width: (100 * row.count / scale) + '%'}} /></span>
        {number(row.count)}</td>
    </tr>)}</tbody>
  </table>
}

function ModeratorDashboardMetrics({data}: {data: Summary}) {
  const delayed = data.overdueHandoverCount > 0
  const scale = Math.max(1, ...data.byCategory.concat(data.byZone).map(row => row.count))
  const missing = total(data.byCategory) - total(data.byZone)
  const rate = data.recoveryRatePercent.toLocaleString('vi-VN', {minimumFractionDigits:1, maximumFractionDigits:1})
  return <>
    <dl className="summary-metrics">
      <div><dt>Tỷ lệ trao trả</dt><dd>{rate}%</dd></div>
      <div><dt>Đã trao trả</dt><dd>{number(data.resolvedReportsCount)}</dd></div>
      <div><dt>Tin đang mở</dt><dd>{number(data.openReportsCount)}</dd></div>
      <div><dt>Yêu cầu chờ duyệt</dt><dd>{number(data.pendingClaimsCount)}</dd></div>
      <div><dt>Chờ bàn giao</dt><dd>{number(data.awaitingHandoverCount)}</dd></div>
      <div className={delayed ? 'summary-late' : undefined}><dt>Quá hạn bàn giao</dt>
        <dd>{number(data.overdueHandoverCount)}</dd></div>
    </dl>
    {delayed && <div className="summary-alert">
      <span><ClockAlert size={20} aria-hidden="true" />Có {number(data.overdueHandoverCount)} yêu cầu chưa bàn giao sau 72 giờ.</span>
      <a href="/moderation/queue?tab=AWAITING_HANDOVER">Xem hồ sơ bàn giao<ArrowRight size={18} aria-hidden="true" /></a>
    </div>}
    <h2>Phân bố tin mất và nhặt được</h2>
    <p>{total(data.byCategory) === 0 ? 'Chưa có tin nào để thống kê.' :
      'Không tính tin đã gỡ.' + (missing ? ' Có ' + number(missing) + ' tin chưa rõ khu vực.' : '')}</p>
    <div className="summary-charts">
      <Distribution title="Theo danh mục" icon={LayoutGrid} rows={data.byCategory} scale={scale} />
      <Distribution title="Theo khu vực" icon={MapPin} rows={data.byZone} scale={scale} />
    </div>
  </>
}

export function Dashboard() {
  return <main className="moderator-dashboard">
    <h1>Tổng quan kiểm duyệt</h1>
    <p>Tỷ lệ trao trả tính trên các tin nhặt được chưa bị gỡ. Yêu cầu chờ duyệt gồm cả yêu cầu đang chờ bổ sung.</p>
    <Load<Summary> path="dashboard">{data => <ModeratorDashboardMetrics data={data} />}</Load>
  </main>
}
