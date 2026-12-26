import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { CatalogPreview } from './CatalogFields'

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

const categories = [
  { code: 'KEYS', name: 'Chìa khóa & Thẻ từ', forceBlurFound: false },
  { code: 'ELECTRONICS', name: 'Thiết bị điện tử', forceBlurFound: true },
]
const zones = [
  { code: 'LIBRARY', name: 'Thư viện Trung tâm', adjacentZoneCodes: ['CANTEEN'] },
  { code: 'CANTEEN', name: 'Căng tin Trung tâm', adjacentZoneCodes: ['LIBRARY'] },
]
const responses = () => vi.fn(async (url: string) =>
  Response.json(url.endsWith('/categories') ? categories : zones))

test('selects categories and neighbors by name with one tap', async () => {
  vi.stubGlobal('fetch', responses())
  render(<CatalogPreview />)
  expect(screen.getByText(/Đang tải danh mục/)).toBeTruthy()
  const electronic = await screen.findByRole('button', { name: 'Thiết bị điện tử' })
  expect(electronic.querySelectorAll('svg')).toHaveLength(1)
  fireEvent.click(electronic)
  expect(electronic.getAttribute('aria-pressed')).toBe('true')
  expect(screen.getByText(/bắt buộc che mờ/)).toBeTruthy()
  fireEvent.click(screen.getByText('Chìa khóa & Thẻ từ'))
  expect(electronic.getAttribute('aria-pressed')).toBe('false')
  fireEvent.click(screen.getByText('Thư viện Trung tâm'))
  expect(screen.getByText(/Liền kề.*Căng tin Trung tâm/)).toBeTruthy()
  expect(document.body.textContent).not.toMatch(/KEYS|LIBRARY/)
})

test('offers retry after failure and an empty response', async () => {
  const request = responses().mockRejectedValueOnce(new Error()).mockResolvedValueOnce(Response.json([]))
  vi.stubGlobal('fetch', request)
  render(<CatalogPreview />)
  expect(await screen.findByRole('alert')).toBeTruthy()
  request.mockResolvedValueOnce(Response.json([]))
  fireEvent.click(screen.getByText('Thử lại'))
  expect(await screen.findByText(/Chưa có danh mục/)).toBeTruthy()
  fireEvent.click(screen.getByText('Thử lại'))
  expect(await screen.findByText('Chìa khóa & Thẻ từ')).toBeTruthy()
})
