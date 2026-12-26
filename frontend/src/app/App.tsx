import { ShieldCheck } from 'lucide-react'
import { AuthPage, AccountLinks } from '../features/auth/AuthPage'
import { CatalogPreview } from '../features/reports/CatalogFields'
import './App.css'

export function App() {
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
      <CatalogPreview />
    </main>
  )
}
