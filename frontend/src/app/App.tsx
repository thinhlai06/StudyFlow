import { ArrowRight, Backpack, KeyRound, MapPin, Search } from 'lucide-react'
import { AuthPage } from '../features/auth/AuthPage'
import { CatalogPreview } from '../features/reports/CatalogFields'
import { ReportEditor } from '../features/reports/FoundReport'
import { AppShell } from '../shared/AppShell'
import { ColdStartBanner } from '../shared/components'
import './App.css'

function Home() {
  return <main className="welcome">
    <section className="cf-intro">
      <div>
        <h1>CampusFind</h1>
        <p>Tìm và trao trả đồ thất lạc trong khuôn viên trường.</p>
        <a className="cf-action" href="/reports/new?type=LOST">Tôi bị mất đồ <ArrowRight size={16} aria-hidden="true" /></a>
      </div>
      <div className="cf-art" aria-hidden="true">
        <Backpack size={78} /><KeyRound size={26} /><MapPin size={28} /><Search size={28} />
      </div>
    </section>
    <p role="status">Bảng tin đang được chuẩn bị. Bạn có thể xem trước danh mục và khu vực.</p>
    <CatalogPreview />
  </main>
}

export function App() {
  const edit = location.pathname.match(/^\/reports\/([a-f0-9-]{36})\/edit$/i)
  const auth = ['/login', '/register'].includes(location.pathname)
  return <>
    <ColdStartBanner />
    {auth ? <AuthPage register={location.pathname === '/register'} /> : <AppShell>
      {location.pathname === '/reports/new' || edit ? <ReportEditor id={edit?.[1]} /> : <Home />}
    </AppShell>}
  </>
}
