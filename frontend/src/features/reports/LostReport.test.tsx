import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { PiiGuardTextarea, ReportTitle } from './LostReport'
import { vietnamTime } from './reportClient'

afterEach(cleanup)

test('private numbers require confirmation again after each edit', () => {
  const submit = vi.fn()
  render(<form onSubmit={event => {event.preventDefault(); submit()}}>
    <PiiGuardTextarea initial="" /><button>Gửi</button>
  </form>)
  const description = screen.getByLabelText('Mô tả công khai')
  const send = screen.getByText('Gửi')
  for (const value of ['Số 12345678', 'Mã 012345678912']) {
    fireEvent.change(description, {target:{ value }})
    expect(screen.getByRole('alert')).toBeTruthy()
    fireEvent.click(send)
    expect(submit).not.toHaveBeenCalled()
    fireEvent.click(screen.getByRole('checkbox'))
  }
  fireEvent.click(send)
  expect(submit).toHaveBeenCalledTimes(1)
  fireEvent.change(description, {target:{value:'Móc màu đen'}})
  expect(screen.queryByRole('alert')).toBeNull()
  fireEvent.click(send)
  expect(submit).toHaveBeenCalledTimes(2)
})

test('renders Vietnamese date at the UTC day boundary', () => {
  expect(vietnamTime('2026-12-25T17:05:00Z')).toBe('2026-12-26T00:05')
})

test('a card title warns about public numbers during input', () => {
  const { rerender } = render(<ReportTitle category="KEYS" />)
  const title = screen.getByLabelText('Tiêu đề')
  fireEvent.change(title, {target: {value: 'Thẻ 12345678'}})
  rerender(<ReportTitle category="DOCUMENTS_CARDS" />)
  expect(screen.getByRole('alert').textContent).toContain('tiêu đề')
  fireEvent.change(title, {target: {value: 'Thẻ ***678'}})
  expect(screen.queryByRole('alert')).toBeNull()
})
