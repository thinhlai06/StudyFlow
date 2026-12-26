import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from '../../app/App'

const id = '18e64a37-a549-4731-be41-932b20232111'
const date = '2026-12-11T08:00:00Z'
const item = {
  foundReportId:id, foundTitle:'Ô xanh', foundCaseCode:'FND-0001', claimId:'first',
  claimantDisplayName:'An Trần', handoverExpiresAt:new Date(Date.now()+3600000).toISOString(),
  handoverAttempts:2, maxHandoverAttempts:5, isHandoverLocked:false,
}
const approved = {
  id:'first',status:'APPROVED',claimantName:item.claimantDisplayName,claimantPastRejections:0,
  createdAt:date,claimantAccountCreatedAt:date,qaHistory:[],evidencePhotos:[],handoverAttempts:0,
  handoverExpiresAt:item.handoverExpiresAt,
}
function visit(responses:Response[],desk=false) {
  const requests:RequestInit[]=[]
  history.replaceState(null,'',desk ? '/moderation/reports/'+id : '/me')
  document.cookie='csrf_token=test; Path=/'
  vi.stubGlobal('fetch',async (url:string,init:RequestInit={})=>{
    if(url==='/health')return Response.json({demoMode:false})
    if(url.endsWith('/auth/me'))return Response.json({role:desk?'MODERATOR':'USER',id:'user',fullName:'Thanh'})
    if(url.includes('/me/reports'))return Response.json({items:[{id,title:item.foundTitle,caseCode:item.foundCaseCode,
      type:'FOUND',handoverMode:'HELD_BY_FINDER',status:'AWAITING_HANDOVER',occurredAt:date}],meta:{page:1,totalPages:1,totalItems:1}})
    if(url.includes('/me/claims'))return Response.json({items:[],meta:{page:1,totalPages:0,totalItems:0}})
    if(url.endsWith('/me/finder-handovers'))return Response.json({items:[item]})
    if(url.endsWith('/moderation/reports/'+id))return Response.json({
      id,title:item.foundTitle,caseCode:item.foundCaseCode,occurredAt:date,images:[],auditLogCount:1,
      handoverMode:'DROPPED_AT_DESK',status:'AWAITING_HANDOVER',
      claims:[{...approved,id:'second',claimantName:'Hà',status:'ON_HOLD'},approved],
    })
    if(url==='/api/v1/claims/first/confirm-handover'){
      requests.push(init)
      return responses.shift()
    }
    throw Error()
  })
  render(<App />)
  return requests
}
const success = () => Response.json({claimId:'first',claimStatus:'HANDED_OVER',foundReportId:id,
  foundReportStatus:'RESOLVED',linkedLostReportResolved:false,handedOverAt:date})
afterEach(()=>{
  cleanup()
  vi.unstubAllGlobals()
  history.replaceState(null,'','/')
  document.cookie='csrf_token=; Max-Age=0; Path=/'
})
async function fill(){
  const input=await screen.findByLabelText('Mã 6 ký tự') as HTMLInputElement
  expect(input.type).toBe('password')
  fireEvent.change(input,{target:{value:'k7m-49p'}})
  return screen.getByRole('button',{name:'Xác nhận đã trao trả'}) as HTMLButtonElement
}

test('finder sees only their exchange and the server attempt count, then the lock',async()=>{
  visit([Response.json({remainingAttempts:2},{status:400}),Response.json({remainingAttempts:0},{status:423})])
  await screen.findByText('An Trần')
  fireEvent.click(await fill())
  await screen.findByText(/còn 2 lượt/i)
  expect((screen.getByLabelText('Mã 6 ký tự') as HTMLInputElement).value).toBe('')
  fireEvent.click(await fill())
  await screen.findByText(/đã bị khóa/i)
  expect(screen.queryByLabelText('Mã 6 ký tự')).toBeNull()
})
test('expired cases cannot be submitted again',async()=>{
  visit([Response.json({code:'HANDOVER_EXPIRED'},{status:409})])
  fireEvent.click(await fill())
  await screen.findByText(/đã hết hạn/i)
  expect(screen.queryByLabelText('Mã 6 ký tự')).toBeNull()
})
test('a concurrent change requires a fresh read',async()=>{
  visit([Response.json({code:'CLAIM_STATE'},{status:409})])
  fireEvent.click(await fill())
  await screen.findByRole('button',{name:'Tải lại trạng thái'})
  expect(screen.queryByLabelText('Mã 6 ký tự')).toBeNull()
})
test('switching dossiers retains a server lock',async()=>{
  visit([Response.json({remainingAttempts:0},{status:423})],true)
  const button=await fill()
  fireEvent.click(screen.getByLabelText('Đã đối chiếu Thẻ SV'))
  fireEvent.click(button)
  await screen.findByText(/đã bị khóa/i)
  fireEvent.click(screen.getByRole('button',{name:/Hà/}))
  fireEvent.click(screen.getByRole('button',{name:/An Trần/}))
  expect(screen.queryByLabelText('Mã 6 ký tự')).toBeNull()
  expect(screen.getByText(/đã bị khóa/i)).toBeTruthy()
})
test('finder can complete without student card and the form disappears',async()=>{
  const requests=visit([success()])
  fireEvent.click(await fill())
  await screen.findByText(/đã bàn giao/i)
  expect(requests).toHaveLength(1)
  expect(screen.queryByLabelText('Mã 6 ký tự')).toBeNull()
})
test('desk defaults to the approved person, requires real card verification and updates custody',async()=>{
  const requests=visit([success()],true)
  const button=await fill()
  expect(button.disabled).toBe(true)
  fireEvent.click(screen.getByLabelText('Đã đối chiếu Thẻ SV'))
  fireEvent.click(button)
  await waitFor(()=>expect(requests).toHaveLength(1))
  expect(requests[0].method).toBe('POST')
  expect(new Headers(requests[0].headers).get('X-CSRF-Token')).toBe('test')
  expect(JSON.parse(String(requests[0].body))).toMatchObject({verifiedStudentId:true,handoverCode:'K7M49P'})
  await screen.findByText(/đã bàn giao/i)
  expect(screen.queryByLabelText('Mã 6 ký tự')).toBeNull()
  expect(screen.getByRole('button',{name:/An Trần/}).getAttribute('aria-pressed')).toBe('true')
})
