import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from '../../app/App'

function visit(empty = false, retry = false) {
  history.replaceState(null, '', '/moderation/dashboard')
  document.cookie = 'csrf_token=test; Path=/'
  const rows = (label: string) => Array.from({length: 8}, (_, i) => ({
    code:'CODE_' + i, name:label + ' ' + (i+1), count:empty ? 0 : i
  }))
  vi.stubGlobal('fetch', async (url:string) => {
    if (url.endsWith('/auth/me')) return Response.json({id:'m', role:'MODERATOR', fullName:'An'})
    if (url==='/health') return Response.json({demoMode:false})
    if (url.endsWith('/moderation/dashboard')) {
      if (retry) { retry = false; throw Error() }
      return Response.json({
        openReportsCount:empty ? 0 : 14, pendingClaimsCount:empty ? 0 : 7,
        awaitingHandoverCount:empty ? 0 : 4, overdueHandoverCount:empty ? 0 : 2,
        resolvedReportsCount:empty ? 0 : 8, recoveryRatePercent:empty ? 0 : 66.7,
        byCategory:rows('Nhóm'), byZone:rows('Vùng'),
      })
    }
    return Response.json({items:[],unreadCount:0})
  })
  render(<App />)
}

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  history.replaceState(null,'','/')
  document.cookie = 'csrf_token=; Max-Age=0; Path=/'
})

test('shows six metrics and all groups, linking overdue handovers to their queue', async () => {
  visit()
  const view = within(await screen.findByRole('main'))
  expect(await view.findByText('66,7%')).toBeTruthy()
  expect(view.getByText('14')).toBeTruthy()
  expect(view.getAllByRole('row')).toHaveLength(16)
  expect(view.getByText('Nhóm 1')).toBeTruthy()
  expect(view.getByText('Vùng 8')).toBeTruthy()
  expect(view.getAllByRole('term')).toHaveLength(6)
  expect(view.getByRole('link',{name:/xem.*bàn giao/i}).getAttribute('href'))
    .toBe('/moderation/queue?tab=AWAITING_HANDOVER')
  expect(document.body.textContent).not.toMatch(/AWAITING_HANDOVER|CODE_/)
})

test('recovers from a failed request and shows empty groups without an overdue action', async () => {
  visit(true, true)
  fireEvent.click(await screen.findByRole('button',{name:'Thử lại'}))
  expect(await screen.findByText('0,0%')).toBeTruthy()
  expect(screen.getByText(/chưa có tin/i)).toBeTruthy()
  expect(screen.getAllByRole('row')).toHaveLength(16)
  expect(screen.queryByRole('link',{name:/xem.*bàn giao/i})).toBeNull()
})
