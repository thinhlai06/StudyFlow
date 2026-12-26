import { render, screen } from '@testing-library/react'
import { expect, test } from 'vitest'
import { App } from './App'

test('presents the campus lost and found start page in Vietnamese', () => {
  render(<App />)
  expect(screen.getByRole('heading', { level: 1 }).textContent).toBe('CampusFind')
  expect(screen.getByRole('main').textContent).toContain('đồ thất lạc')
  expect(screen.getByRole('status').textContent).toContain('đang được chuẩn bị')
})
