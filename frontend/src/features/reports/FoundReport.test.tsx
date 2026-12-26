import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { FoundForm } from './FoundReport'

const catalog = {
  categories: [
    {code:'KEYS', name:'Chìa khóa', forceBlurFound:false},
    {code:'DOCUMENTS_CARDS', name:'Giấy tờ', forceBlurFound:true},
  ],
  zones:[{code:'LIBRARY', name:'Thư viện', adjacentZoneCodes:[]}],
}
afterEach(() => { cleanup(); vi.unstubAllGlobals() })
const change = (text: string,value:string) => fireEvent.change(screen.getByLabelText(text),{target:{value}})
const click = (text:string) => fireEvent.click(screen.getByText(text))

test('found reports keep the card holder name but block public numbers on both fields', () => {
  render(<FoundForm initial={null} catalog={catalog} query={new URLSearchParams()} />)
  click('Chìa khóa')
  const blur = screen.getByRole('checkbox') as HTMLInputElement
  expect(blur.checked).toBe(true)
  fireEvent.click(blur)
  expect(blur.checked).toBe(false)
  click('Giấy tờ')
  expect(blur.disabled && blur.checked).toBe(true)
  change('Tiêu đề', 'Thẻ 01234567')
  expect(screen.getByRole('alert')).toBeTruthy()
  click('Tiếp tục')
  expect(screen.queryByText('Ghi chú bí mật')).toBeNull()
  change('Tiêu đề', 'Thẻ An Nguyễn')
  change('Mã đã che', '***044')
  expect(screen.getByText('MSSV ***044')).toBeTruthy()
  change('Mô tả công khai', '012345678912')
  click('Tiếp tục')
  expect(screen.queryByText('Ghi chú bí mật')).toBeNull()
  change('Mô tả công khai','Đã nhặt trước cửa')
  click('Tiếp tục')
  click('Tôi đang giữ')
  expect((screen.getByLabelText('Ghi chú bí mật') as HTMLTextAreaElement).required).toBe(true)
  change('Thông tin liên hệ', 'Tôi giữ ở thư viện')
  click('Quay lại')
  expect((screen.getByLabelText('Tiêu đề') as HTMLInputElement).value).toBe('Thẻ An Nguyễn')
  click('Tiếp tục')
  expect((screen.getByLabelText('Thông tin liên hệ') as HTMLInputElement).value).toBe('Tôi giữ ở thư viện')
})

test('the public hint follows the found report to the desk without hidden finder data', async () => {
  const request = vi.fn<(path:string, options: RequestInit) => Promise<Response>>(async () => new Response(null,{status:409}))
  vi.stubGlobal('fetch',request)
  const id='42494a28-86f7-4bee-9f66-000000000001'
  const query=new URLSearchParams({hintLostReportId:id,categoryCode:'KEYS',zoneCode:'LIBRARY'})
  render(<FoundForm initial={null} catalog={catalog} query={query} />)
  expect(screen.getByText('Chìa khóa').getAttribute('aria-pressed')).toBe('true')
  change('Tiêu đề','Chìa khóa nhỏ')
  click('Tiếp tục')
  click('Tôi đang giữ')
  change('Thông tin liên hệ','ChiRiêng')
  click('Đã gửi tại quầy')
  change('Tên quầy','Quầy A')
  click('Đăng tin nhặt được')
  expect(await screen.findByRole('alert')).toBeTruthy()
  const form = request.mock.calls[0][1].body as FormData
  expect(form.get('hintLostReportId')).toBe(id)
  expect(form.get('handoverMode')).toBe('DROPPED_AT_DESK')
  expect(form.get('zoneCode')).toBe('LIBRARY')
  expect(form.get('finderContactInfo')).toBeNull()
})

test('locked found reports have no edit or close actions', () => {
  const item = {id:'1',caseCode:'FND-0001',type:'FOUND',status:'UNDER_VERIFICATION',
    title:'Thẻ An Nguyễn',categoryCode:'DOCUMENTS_CARDS',publicDescription:'',images:[],
    occurredAt:'2026-05-05T12:00:00Z',zoneCode:null,isOwner:true,ownerDetails:{blurPublicPhoto:true}}
  render(<FoundForm initial={item} catalog={catalog} query={new URLSearchParams()} />)
  expect(screen.getByText(/đã khóa/i)).toBeTruthy()
  expect(screen.queryByText('Đóng tin')).toBeNull()
  expect(screen.queryByRole('button',{name:'Tiếp tục'})).toBeNull()
})
