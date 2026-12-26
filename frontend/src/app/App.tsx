import { AuthPage } from '../features/auth/AuthPage'
import { Matches } from '../features/matching/Matches'
import { ReportDetail } from '../features/reports/ReportDetail'
import { PublicFeed } from '../features/reports/PublicFeed'
import { ReportEditor } from '../features/reports/FoundReport'
import { AppShell } from '../shared/AppShell'
import { ColdStartBanner } from '../shared/components'
import './App.css'

export function App() {
  const edit = location.pathname.match(/^\/reports\/([a-f0-9-]{36})\/edit$/i)
  const report = location.pathname.match(/^\/reports\/([a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12})\/?$/i)
  const auth = ['/login', '/register'].includes(location.pathname)
  return <>
    <ColdStartBanner />
    {auth ? <AuthPage register={location.pathname === '/register'} /> : <AppShell>
      {location.pathname === '/reports/new' || edit ? <ReportEditor id={edit?.[1]} />
        : report ? <ReportDetail key={report[1]} id={report[1]} />
        : location.pathname === '/matches' ? <Matches /> : <PublicFeed />}
    </AppShell>}
  </>
}
