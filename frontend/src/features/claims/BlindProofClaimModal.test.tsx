import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { ReportDetail } from '../reports/ReportDetail'

if (!HTMLDialogElement.prototype.showModal) {
  HTMLDialogElement.prototype.showModal = function () { this.open = true }
  HTMLDialogElement.prototype.close = function () { this.open = false }
}
const id = '626dccdc-c44e-4915-a4af-256ffe72de6b'
const lost = '626dccdc-c44e-4915-a4af-256ffe72de6c'
const claim = '626dccdc-c44e-4915-a4af-256ffe72de6d'
const report = {id,type:'FOUND',status:'UNDER_VERIFICATION',canSubmitClaim:true,categoryCode:'KEYS',
  title:'Chìa khóa',caseCode:'FND-01',categoryName:'Chìa khóa',occurredAt:'2026-04-01T03:00:00Z',images:[]}
const proof = 'Có ba chiếc chìa và một móc hình cá voi màu tím'
const original = {id:claim,status:'NEED_MORE_INFO',proofText:proof,foundReport:report,lostReportId:lost,
  evidencePhotos:[],moderatorNote:'Trên móc có khắc chữ gì?'}

function mount(existing=false, fail=false, saved: object=original) {
  document.cookie = 'csrf_token=test; Path=/'
  history.replaceState(null,'','/reports/' + id + (existing ? '?claimId='+claim : '?foundReportId='+id+'&lostReportId='+lost))
  const api=vi.fn(async (path: string, init:RequestInit={}) => {
    if (path.endsWith('/auth/me')) return Response.json({role:'USER',id:'student'})
    if (path.endsWith('/reports/'+id)) return Response.json(report)
    if (path.includes('/me/reports')) return Response.json({items:[{id:lost,type:'LOST',status:'OPEN',title:'Chìa màu bạc',caseCode:'LST-01'}],meta:{totalPages:1}})
    if (path.endsWith('/claims/'+claim)) return Response.json(saved)
    if (init.method!=='POST'||new Headers(init.headers).get('X-CSRF-Token')!=='test') throw Error()
    const body=init.body as FormData
    if (path.endsWith('/claims') && body.get('proofText')===proof && body.get('lostReportId')===lost) {
      if (fail) return new Response(null,{status:429,headers:{'Retry-After':'18'}})
      return Response.json({...original,status:'PENDING',moderatorNote:null},{status:201})
    }
    if (path.endsWith('/supplement') && body.get('additionalProof')==='Tên tiếng Anh của cá voi') {
      return Response.json({...original,status:'PENDING',proofText:proof+'\nTên tiếng Anh của cá voi'})
    }
    if (path.endsWith('/withdraw')) return Response.json({...original,status:'WITHDRAWN'})
    throw Error()
  })
  vi.stubGlobal('fetch',api)
  render(<ReportDetail id={id} />)
  return api
}
const approved = {...original,status:'APPROVED',pickupSlip:{
  handoverMode:'DROPPED_AT_DESK',deskName:'Quầy thư viện',handoverCode:'K7M49P',
  handoverExpiresAt:'2099-01-01T19:15:00Z'}}

test('displays a desk pickup slip in Vietnam time and copies only the code',async()=>{
  const writeText=vi.fn().mockResolvedValue(undefined)
  vi.stubGlobal('navigator',{clipboard:{writeText}})
  mount(true,false,approved)
  await screen.findByText('K7M 49P')
  expect(screen.getByText('Quầy thư viện')).toBeTruthy()
  expect(screen.getByText(/02:15.*02\/01\/2099/)).toBeTruthy()
  fireEvent.click(screen.getByRole('button',{name:'Sao chép mã'}))
  await screen.findByText('Đã sao chép mã')
  expect(writeText).toHaveBeenCalledWith('K7M49P')
})

test('shows the direct meetup and warns against messaging the code',async()=>{
  vi.stubGlobal('navigator',{clipboard:{writeText:async()=>{throw Error()}}})
  mount(true,false,{...approved,pickupSlip:{...approved.pickupSlip,handoverMode:'HELD_BY_FINDER',
    finderDisplayName:'Hà An',finderContactInfo:'Liên hệ tại sảnh',preferredMeetupNote:'Thứ tư'}})
  await screen.findByText('Liên hệ tại sảnh')
  expect(screen.getByText('Thứ tư')).toBeTruthy()
  expect(screen.getByText(/Zalo/)).toBeTruthy()
  expect(screen.queryByText('Quầy thư viện')).toBeNull()
  fireEvent.click(screen.getByRole('button',{name:'Sao chép mã'}))
  await screen.findByText(/không thể sao chép/i)
})

test('does not offer to copy a locked pickup code',async()=>{
  mount(true,false,{...approved,isHandoverLocked:true})
  await screen.findByText(/mã đã bị khóa/i)
  expect(screen.queryByRole('button',{name:'Sao chép mã'})).toBeNull()
})
afterEach(()=>{
  cleanup()
  vi.useRealTimers()
  vi.unstubAllGlobals()
  document.cookie='csrf_token=; Max-Age=0; Path=/'
  history.replaceState(null,'','/')
})

test('submits only on confirmation and keeps the linked lost report and private proof',async()=>{
  const api=mount()
  const field=await screen.findByRole('textbox')
  expect(api.mock.calls.filter(([,init])=>init?.method==='POST')).toHaveLength(0)
  const send=screen.getByRole('button',{name:'Gửi yêu cầu nhận đồ'}) as HTMLButtonElement
  expect(send.disabled).toBe(true)
  fireEvent.change(field,{target:{value:proof}})
  await waitFor(()=>expect(send.disabled).toBe(false))
  fireEvent.click(send)
  await screen.findByText('Chờ duyệt')
  expect(screen.getByText(proof)).toBeTruthy()
  expect(location.search).toBe('?claimId='+claim)
})

test('loads a question and supplements before confirming withdrawal',async()=>{
  mount(true)
  await screen.findByText(original.moderatorNote)
  fireEvent.change(screen.getByRole('textbox'),{target:{value:'Tên tiếng Anh của cá voi'}})
  fireEvent.click(screen.getByRole('button',{name:'Gửi bổ sung'}))
  await screen.findByText('Chờ duyệt')
  expect(screen.getByText(/Tên tiếng Anh/)).toBeTruthy()
  fireEvent.click(screen.getByRole('button',{name:'Rút yêu cầu'}))
  expect(screen.queryByText('Đã rút yêu cầu')).toBeNull()
  fireEvent.click(screen.getByRole('button',{name:'Xác nhận rút'}))
  await screen.findByText('Đã rút yêu cầu')
})

test('limits the file picker to two photos',async()=>{
  mount()
  const field=await screen.findByRole('textbox')
  const file=new File(['img'],'a.jpg',{type:'image/jpeg'})
  fireEvent.change(screen.getByLabelText(/Thêm ảnh/),{target:{files:[file,file,file]}})
  await screen.findByText(/tối đa 2 ảnh/i)
  expect((field as HTMLTextAreaElement).value).toBe('')
})

test('429 preserves typed proof and shows retry delay',async()=>{
  mount(false,true)
  const field=await screen.findByRole('textbox')
  fireEvent.change(field,{target:{value:proof}})
  const send=screen.getByRole('button',{name:'Gửi yêu cầu nhận đồ'}) as HTMLButtonElement
  await waitFor(()=>expect(send.disabled).toBe(false))
  fireEvent.click(send)
  await screen.findByText(/18 giây/)
  expect((field as HTMLTextAreaElement).value).toBe(proof)
})

test('does not show private proof on a different report', async () => {
  mount(true,false,{...original,foundReport:{...report,id:lost}})
  await screen.findByText(/không thuộc tin này/)
  expect(screen.queryByText(proof)).toBeNull()
  expect(screen.queryByRole('textbox')).toBeNull()
})

test('a held claim allows withdrawal but no supplement or new claim', async () => {
  mount(true,false,{...original,status:'ON_HOLD'})
  await screen.findByText('Tạm giữ')
  expect(screen.getByRole('button',{name:'Rút yêu cầu'})).toBeTruthy()
  expect(screen.queryByRole('button',{name:'Gửi xác minh'})).toBeNull()
  expect(screen.queryByRole('textbox')).toBeNull()
})


async function throttle(code:string, delay?:string) {
  const api = mount()
  const field = await screen.findByRole('textbox')
  fireEvent.change(field,{target:{value:proof}})
  const send = screen.getByRole('button',{name:'Gửi yêu cầu nhận đồ'}) as HTMLButtonElement
  await waitFor(()=>expect(send.disabled).toBe(false))
  api.mockResolvedValueOnce(Response.json({code},{status:429,headers:delay ? {'Retry-After':delay} : {}}))
  vi.useFakeTimers()
  await act(async()=>{ fireEvent.click(send) })
  return {send,api,field:field as HTMLTextAreaElement}
}

test('counts down to manual retry without losing the linked proof',async()=>{
  const {send,api,field} = await throttle('CLAIM_COOLDOWN_ACTIVE','61')
  expect(screen.getByRole('timer').textContent).toContain('1 phút 01 giây')
  expect(send.disabled).toBe(true)
  await act(()=>vi.advanceTimersByTimeAsync(60000))
  expect(screen.getByRole('timer').textContent).toContain('1 giây')
  expect(send.disabled).toBe(true)
  await act(()=>vi.advanceTimersByTimeAsync(1000))
  expect(screen.queryByRole('timer')).toBeNull()
  expect(field.value).toBe(proof)
  expect(send.disabled).toBe(false)
  expect(api.mock.calls.filter(([,init])=>init?.method==='POST')).toHaveLength(1)
  await act(async()=>{ fireEvent.click(send) })
  expect(screen.getByText('Chờ duyệt')).toBeTruthy()
})

test('maximum attempts locks submission without inventing a retry time',async()=>{
  const {send,field} = await throttle('CLAIM_MAX_ATTEMPTS_REACHED')
  expect(screen.getByRole('alert').textContent).toMatch(/đủ 3 yêu cầu/)
  expect(screen.queryByRole('timer')).toBeNull()
  expect(send.disabled).toBe(true)
  expect(field.value).toBe(proof)
})

test('missing cooldown header does not imply an upload error or permanent lock',async()=>{
  const {send} = await throttle('CLAIM_COOLDOWN_ACTIVE')
  expect(screen.getByRole('alert').textContent).toMatch(/15 phút/)
  expect(screen.queryByRole('timer')).toBeNull()
  expect(send.disabled).toBe(false)
})
