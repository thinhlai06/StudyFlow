import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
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

function mount(existing=false, fail=false, saved=original) {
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
afterEach(()=>{
  cleanup()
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
