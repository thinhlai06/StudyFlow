import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Profiler } from 'react'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from '../../app/App'

if (!HTMLDialogElement.prototype.showModal) {
  HTMLDialogElement.prototype.showModal = function () { this.open = true }
  HTMLDialogElement.prototype.close = function () { this.open = false }
}
const id='609b81ae-5d21-4ef0-a290-303a718a6405'
const date='2026-12-11T20:30:00Z'
const proof={id:'a',claimantName:'Hà An',claimantPastRejections:0,claimantAccountCreatedAt:date,
  createdAt:date,status:'PENDING',qaHistory:[{kind:'INITIAL_PROOF',content:'Móc bạc tròn',createdAt:date}],
  evidencePhotos:[{id:'img',presignedUrl:'/evidence'}]}
const item={id,caseCode:'FND-007',title:'Chìa khóa',categoryName:'Chìa khóa',status:'UNDER_VERIFICATION',
  createdAt:date,occurredAt:date,secretVerificationNote:'Chìa đồng xước',handoverMode:'DROPPED_AT_DESK',
  images:[{id:'original',origUrl:'/original'}],auditLogCount:1,claims:[proof,{...proof,id:'b',claimantName:'Bình',evidencePhotos:[]}]}
function visit(path:string, stale=false, onCommit?:()=>void) {
  history.replaceState(null,'',path)
  document.cookie='csrf_token=test; Path=/'
  const api=vi.fn(async (url:string, init: RequestInit={})=>{
    if(url==='/health')return Response.json({demoMode:false})
    if(url.endsWith('/auth/me'))return Response.json({role:'MODERATOR',fullName:'Cán bộ',id:'staff'})
    if(url.includes('/moderation/queue')) return Response.json({items:[{...item,foundReportId:id,pendingClaimCount:2,totalClaimCount:2,isOverdue:true,oldestWaitingAt:date}],meta:{page:1,totalPages:1,totalItems:1}})
    if(url.endsWith('/audit-logs'))return Response.json({items:[{id:'x',actorName:'Cán bộ',actorRole:'MODERATOR',action:'REQUEST_MORE_INFO',entityType:'CLAIM',targetSummary:'Hà An',reason:'Màu gì?',createdAt:date}]})
    if(url.endsWith('/reports/'+id))return Response.json(item)
    if(url.endsWith('/claims/a/approve') && init.method==='POST' && new Headers(init.headers).get('X-CSRF-Token')==='test'){
      if(stale)return new Response(null,{status:409})
      return Response.json({...item,status:'AWAITING_HANDOVER',claims:[
        {...proof,status:'APPROVED'},{...item.claims[1],status:'ON_HOLD'}]})
    }
    if(url.endsWith('/claims/a/request-info') && new Headers(init.headers).get('X-CSRF-Token')==='test' &&
      JSON.parse(String(init.body)).reason==='Mô tả kỹ hơn về móc khóa?')return Response.json({...item,claims:[{...proof,status:'NEED_MORE_INFO'}]})
    if(init.method==='POST' && new Headers(init.headers).get('X-CSRF-Token')==='test'){
      const {reason}=JSON.parse(String(init.body))
      if(url.endsWith('/claims/a/revoke') && reason==='Sai Thẻ SV')return Response.json({...item,claims:[{...proof,status:'REVOKED'},item.claims[1]]})
      if(url.endsWith('/reports/'+id+'/remove') && reason==='Tin chứa thông tin riêng tư')return stale
        ? new Response(null,{status:409}) : Response.json({...item,status:'REMOVED',images:[]})
    }
    throw Error()
  })
  vi.stubGlobal('fetch',api)
  render(onCommit ? <Profiler id="workbench" onRender={onCommit}><App /></Profiler> : <App />)
}
afterEach(()=>{cleanup();vi.unstubAllGlobals();history.replaceState(null,'','/');document.cookie='csrf_token=; Max-Age=0; Path=/'})

test('links a grouped queue item and exposes four filters',async()=>{
  visit('/moderation/queue')
  await screen.findByText('Chìa khóa')
  expect(document.querySelector('a[href="/moderation/reports/'+id+'"]')).toBeTruthy()
  expect(screen.getByText('Quá hạn')).toBeTruthy()
  expect(screen.getByText('Đã hoàn tất')).toBeTruthy()
  expect(screen.getByText('Chờ bổ sung')).toBeTruthy()
})

test('switches evidence and zooms the selected pair without leaking enum labels',async()=>{
  visit('/moderation/reports/'+id)
  await screen.findByText('Móc bạc tròn')
  fireEvent.keyDown(window,{key:'z'})
  const dialog=screen.getByRole('dialog')
  expect(dialog.querySelectorAll('img').length).toBe(2)
  for(const name of ['1.6x','2.2x','1x']){
    const button=screen.getByRole('button',{name})
    fireEvent.click(button)
    expect(button.getAttribute('aria-pressed')).toBe('true')
  }
  fireEvent(dialog,new Event('cancel'))
  fireEvent.click(screen.getByRole('button',{name:/Bình/}))
  expect(document.querySelector('img[src="/evidence"]')).toBeNull()
  fireEvent.click(screen.getByRole('button',{name:/Nhật ký kiểm toán/}))
  await screen.findByText('Màu gì?')
  expect(screen.getByRole('dialog').textContent).toContain('03:30 · 12/12/2026')
  expect(document.body.textContent).not.toMatch(/REQUEST_MORE_INFO|PENDING|MODERATOR|UNDER_VERIFICATION/)
})

test('requires a private question and refreshes the case on success',async()=>{
  visit('/moderation/reports/'+id)
  fireEvent.click(await screen.findByRole('button',{name:'Hỏi thêm bằng chứng'}))
  expect(screen.getByRole('dialog').textContent).toMatch(/không tiết lộ/i)
  const button=screen.getByRole('button',{name:'Gửi câu hỏi'}) as HTMLButtonElement
  expect(button.disabled).toBe(true)
  fireEvent.change(screen.getByRole('textbox'),{target:{value:'Mô tả kỹ hơn về móc khóa?'}})
  fireEvent.click(button)
  await waitFor(()=>expect(screen.queryByRole('dialog')).toBeNull())
  expect(screen.getByText('Chờ bổ sung bằng chứng')).toBeTruthy()
})

test('names unseen competitors before approval and refreshes custody without the code',async()=>{
  visit('/moderation/reports/'+id)
  const approve = await screen.findByRole('button',{name:'Phê duyệt trao trả'})
  fireEvent.click(approve)
  expect(screen.getByRole('dialog').textContent).toMatch(/chưa xem.*Bình/i)
  fireEvent.click(screen.getByRole('button',{name:'Quay lại xem'}))
  expect(screen.getByRole('button',{name:/Bình/}).getAttribute('aria-pressed')).toBe('true')
  fireEvent.click(screen.getByRole('button',{name:/Hà An/}))
  fireEvent.click(screen.getByRole('button',{name:'Phê duyệt trao trả'}))
  expect(screen.getByRole('dialog').textContent).not.toMatch(/chưa xem/i)
  expect(screen.getByRole('dialog').textContent).toMatch(/tạm giữ.*Bình/i)
  fireEvent.click(screen.getByRole('button',{name:'Xác nhận phê duyệt'}))
  await screen.findByText('Đã phê duyệt — Chờ nhận đồ')
  expect(screen.getByText('Chờ trao trả').getAttribute('aria-current')).toBe('step')
  expect(screen.queryByText('Phê duyệt trao trả')).toBeNull()
  fireEvent.click(screen.getByRole('button',{name:/Bình/}))
  expect(screen.getByText('Tạm giữ')).toBeTruthy()
})

test('requests a fresh case after a concurrent approval',async()=>{
  visit('/moderation/reports/'+id,true)
  fireEvent.click(await screen.findByRole('button',{name:'Phê duyệt trao trả'}))
  fireEvent.click(screen.getByRole('button',{name:'Xác nhận phê duyệt'}))
  await screen.findByRole('button',{name:'Tải lại trạng thái'})
  expect(screen.getByRole('dialog').textContent).toMatch(/đã thay đổi/i)
})

test('opens revoke empty each time, restores review and clears the handover form',async()=>{
  visit('/moderation/reports/'+id)
  fireEvent.click(await screen.findByRole('button',{name:'Phê duyệt trao trả'}))
  fireEvent.click(screen.getByRole('button',{name:'Xác nhận phê duyệt'}))
  const revoke = await screen.findByRole('button',{name:'Thu hồi phê duyệt'})
  fireEvent.click(revoke)
  const reason=()=>screen.getByLabelText('Lý do') as HTMLTextAreaElement
  expect(reason().value).toBe('')
  expect((screen.getByRole('button',{name:'Xác nhận thu hồi'}) as HTMLButtonElement).disabled).toBe(true)
  for(const name of ['Quá 72 giờ không đến','Sai sót đối chiếu']){
    fireEvent.click(screen.getByRole('button',{name}))
    expect(reason().value).toBe(name)
  }
  fireEvent(screen.getByRole('dialog'),new Event('cancel'))
  fireEvent.click(revoke)
  expect(reason().value).toBe('')
  fireEvent.click(screen.getByRole('button',{name:'Sai Thẻ SV'}))
  fireEvent.click(screen.getByRole('button',{name:'Xác nhận thu hồi'}))
  await waitFor(()=>expect(screen.queryByRole('dialog')).toBeNull())
  expect(screen.getByText('Đối chiếu').getAttribute('aria-current')).toBe('step')
  expect(screen.queryByText('Thu hồi phê duyệt')).toBeNull()
})

test.each([true,false])('warns before removal and handles concurrent changes %s',async(stale)=>{
  visit('/moderation/reports/'+id,stale)
  fireEvent.click(await screen.findByRole('button',{name:'Gỡ tin'}))
  expect(screen.getByRole('dialog').textContent).toMatch(/không thể hoàn tác/i)
  const submit=screen.getByRole('button',{name:'Xác nhận gỡ tin'}) as HTMLButtonElement
  fireEvent.change(screen.getByLabelText('Lý do'),{target:{value:' 123456789 '}})
  expect(submit.disabled).toBe(true)
  fireEvent.change(screen.getByLabelText('Lý do'),{target:{value:' Tin chứa thông tin riêng tư '}})
  fireEvent.click(submit)
  if(stale)await screen.findByRole('button',{name:'Tải lại trạng thái'})
  else {
    await screen.findByText('Đã gỡ tin')
    expect(document.querySelector('img[src="/original"]')).toBeNull()
    expect(screen.queryByText('Phê duyệt trao trả')).toBeNull()
  }
})


test('accepts the first Z as soon as both comparison images are on screen', async()=>{
  let pressed = false
  visit('/moderation/reports/'+id, false, ()=>{
    if (pressed || !document.querySelector('img[src="/evidence"]')) return
    pressed = true
    window.dispatchEvent(new KeyboardEvent('keydown',{key:'z'}))
  })
  await screen.findByText('Móc bạc tròn')
  expect(pressed).toBe(true)
  const dialog = await screen.findByRole('dialog',{name:'So sánh ảnh'})
  expect(dialog.querySelectorAll('img')).toHaveLength(2)
})
