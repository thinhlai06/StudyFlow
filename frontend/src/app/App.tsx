import { ShieldCheck } from 'lucide-react'
import { AuthPage, AccountLinks } from '../features/auth/AuthPage'
import { CatalogPreview } from '../features/reports/CatalogFields'
import { LostReport } from '../features/reports/LostReport'
import './App.css'

export function App() {
  const edit = location.pathname.match(/^\/reports\/([a-f0-9-]{36})\/edit$/i)
  if (location.pathname === '/reports/new' || edit) return <LostReport id={edit?.[1]} />
  if (location.pathname === '/login' || location.pathname === '/register') {
    return <AuthPage register={location.pathname === '/register'} />
  }
  return (
    <main className="welcome">
      <ShieldCheck size={32} strokeWidth={1.75} aria-hidden="true" />
      <h1>CampusFind</h1>
      <p>Tìm và trao trả đồ thất lạc trong khuôn viên trường.</p>
      <p role="status">Bảng tin đang được chuẩn bị.</p>
      <AccountLinks />
      <a className="report-start" href="/reports/new">Tôi bị mất đồ</a>
      <CatalogPreview />
    </main>
  )
}
