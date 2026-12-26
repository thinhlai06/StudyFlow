import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from '../../app/App'

if (!HTMLDialogElement.prototype.showModal) {
  HTMLDialogElement.prototype.showModal = function () { this.open = true }
  HTMLDialogElement.prototype.close = function () { this.open = false }
}
const report = {id:'r',title:'Chìa khóa',type:'FOUND',status:'AWAITING_HANDOVER',caseCode:'FND-01',
  handoverMode:'HELD_BY_FINDER',categoryCode:'KEYS',categoryName:'Chìa khóa',occurredAt:'2026-12-26T08:00:00Z'}
const due = new Date(Date.now()+3600000).toISOString()
const claim = {id:'c',status:'NEED_MORE_INFO',foundReport:report,proofText:'Trên chìa có vết xước.',
  moderatorNote:'Vết xước nằm ở đâu?',evidencePhotos:[],pickupSlip:null}
const list = (items:unknown[])=>Response.json({items,meta:{page:1,totalPages:items.length?1:0,totalItems:items.length}})
function visit(empty=false) {
  history.replaceState(null,'','/me')
  document.cookie='csrf_token=test; Path=/'
  vi.stubGlobal('fetch',async(url:string,init:RequestInit={})=>{
    if(url.endsWith('/auth/me'))return Response.json({id:'me',role:'USER',fullName:'Hà An'})
    if(url==='/health')return Response.json({demoMode:false})
    if(empty && url.includes('/me/'))return list([])
    if(url.includes('/me/reports'))return list([{...report,id:'lost',caseCode:'LST-01',title:'Bút',type:'LOST',status:'CLOSED'},report])
    if(url.includes('/me/claims'))return list([
      {...claim,id:'a',status:'APPROVED',foundReport:{...report,title:'Tai nghe',id:'desk'},pickupSlip:{
        handoverCode:'K7M49P',handoverMode:'DROPPED_AT_DESK',deskName:'Quầy A',handoverExpiresAt:due}},
      claim,{...claim,id:'other',moderatorNote:'Chiếc chìa màu gì?'}])
    if(url.includes('/me/finder-handovers'))return list([{claimId:'exchange',foundReportId:'r',foundCaseCode:report.caseCode,
      foundTitle:report.title,claimantDisplayName:'Hải',handoverExpiresAt:due,handoverAttempts:1,maxHandoverAttempts:5}])
    if(init.method==='POST' && url.endsWith('/c/supplement') && (init.body as FormData).get('additionalProof')==='Gần phần đuôi khóa')
      return Response.json({...claim,status:'PENDING'})
    if(init.method==='POST' && url.endsWith('/c/withdraw'))return Response.json({...claim,status:'WITHDRAWN'})
    throw Error('Unexpected request')
  })
  render(<App />)
}
afterEach(()=>{cleanup();vi.unstubAllGlobals();history.replaceState(null,'','/');document.cookie='csrf_token=; Max-Age=0; Path=/'})
const claims=()=>screen.getByRole('button',{name:'Yêu cầu nhận đồ'})

test('empty tabs lead to publishing and discovery',async()=>{
  visit(true)
  const main=within((await screen.findByText('Bạn chưa đăng tin nào')).closest('main')!)
  expect(main.getByRole('link',{name:'Đăng tin mới'}).getAttribute('href')).toContain('/reports/new')
  fireEvent.click(claims())
  await main.findByText('Bạn chưa gửi yêu cầu nhận đồ')
  expect(main.getByRole('link',{name:'Tìm trên bảng tin'}).getAttribute('href')).toBe('/')
})

test('pins one slip across tabs and places the handover only on the matching report',async()=>{
  visit()
  await screen.findByText('Quầy A')
  expect(screen.getByText('K7M 49P')).toBeTruthy()
  expect(screen.getByText(/Zalo/)).toBeTruthy()
  const input=await screen.findByLabelText('Mã 6 ký tự')
  expect(input.closest('article')?.textContent).toContain('FND-01')
  expect(input.closest('article')?.textContent).toMatch(/chỉ nhập mã khi gặp trực tiếp/i)
  expect(input.closest('article')?.textContent).not.toContain('LST-01')
  expect(screen.getByText('Hải')).toBeTruthy()
  fireEvent.click(claims())
  await screen.findByText('Vết xước nằm ở đâu?')
  expect(screen.getAllByText('K7M 49P')).toHaveLength(1)
  expect(document.body.textContent).not.toMatch(/PENDING|NEED_MORE_INFO|APPROVED|FOUND/)
})

test('labels each supplement independently and confirms withdrawal inline',async()=>{
  visit()
  fireEvent.click(await screen.findByRole('button',{name:'Yêu cầu nhận đồ'}))
  const question=await screen.findByText('Vết xước nằm ở đâu?')
  const row=within(question.closest('article')!)
  const form=row.getByLabelText('Bằng chứng bổ sung')
  expect(form).not.toBe(screen.getAllByLabelText('Bằng chứng bổ sung')[1])
  fireEvent.change(form,{target:{value:'Gần phần đuôi khóa'}})
  fireEvent.click(row.getByRole('button',{name:'Gửi bổ sung'}))
  await row.findByText('Chờ duyệt')
  fireEvent.click(row.getByRole('button',{name:'Rút yêu cầu'}))
  fireEvent.click(screen.getByRole('button',{name:'Giữ yêu cầu'}))
  expect(row.getByText('Chờ duyệt')).toBeTruthy()
  fireEvent.click(row.getByRole('button',{name:'Rút yêu cầu'}))
  fireEvent.click(screen.getByRole('button',{name:'Xác nhận rút'}))
  await row.findByText('Đã rút yêu cầu')
})
