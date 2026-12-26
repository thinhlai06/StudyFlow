import { AuthPage } from '../features/auth/AuthPage'
import { Tracking } from '../features/claims/Tracking'
import { Matches } from '../features/matching/Matches'
import { Dashboard } from '../features/moderation/Dashboard'
import { ModerationQueue, Workbench } from '../features/moderation/Workbench'
import { ReportDetail } from '../features/reports/ReportDetail'
import { PublicFeed } from '../features/reports/PublicFeed'
import { ReportEditor } from '../features/reports/FoundReport'
import { AppShell } from '../shared/AppShell'
import { ColdStartBanner } from '../shared/components'
import './App.css'

export function App() {
  const dossier = location.pathname.match(/^\/moderation\/reports\/([a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12})\/?$/i)
  const edit = location.pathname.match(/^\/reports\/([a-f0-9-]{36})\/edit$/i)
  const report = location.pathname.match(/^\/reports\/([a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12})\/?$/i)
  const auth = ['/login', '/register'].includes(location.pathname)
  return <>
    <ColdStartBanner />
    {auth ? <AuthPage register={location.pathname === '/register'} /> : <AppShell>
      {location.pathname === '/reports/new' || edit ? <ReportEditor id={edit?.[1]} />
        : report ? <ReportDetail key={report[1]} id={report[1]} />
        : dossier ? <Workbench key={dossier[1]} id={dossier[1]} />
        : location.pathname === '/moderation/dashboard' ? <Dashboard />
        : location.pathname === '/moderation/queue' ? <ModerationQueue />
        : location.pathname === '/me' ? <Tracking />
        : location.pathname === '/matches' ? <Matches /> : <PublicFeed />}
    </AppShell>}
  </>
}
