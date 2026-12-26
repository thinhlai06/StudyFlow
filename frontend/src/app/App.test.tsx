import { render, screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import { App } from './App'

test('opens the searchable lost and found feed in Vietnamese', () => {
  render(<App />)
  expect(screen.getByRole('heading', { level: 1 }).textContent).toBe('Bảng tin khuôn viên')
  expect(screen.getByRole('main').textContent).toContain('đồ thất lạc')
  expect(screen.getByRole('status').textContent).toContain('Đang tải bảng tin')
  expect(screen.getByRole('searchbox')).toBeTruthy()
})
