import { AuthPage } from '../features/auth/AuthPage'
import { PublicFeed } from '../features/reports/PublicFeed'
import { ReportEditor } from '../features/reports/FoundReport'
import { AppShell } from '../shared/AppShell'
import { ColdStartBanner } from '../shared/components'
import './App.css'

export function App() {
  const edit = location.pathname.match(/^\/reports\/([a-f0-9-]{36})\/edit$/i)
  const auth = ['/login', '/register'].includes(location.pathname)
  return <>
    <ColdStartBanner />
    {auth ? <AuthPage register={location.pathname === '/register'} /> : <AppShell>
      {location.pathname === '/reports/new' || edit ? <ReportEditor id={edit?.[1]} /> : <PublicFeed />}
    </AppShell>}
  </>
}
