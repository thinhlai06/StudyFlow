import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, test } from 'vitest'
import { VisionConsent } from './VisionConsent'

afterEach(cleanup)

const first = new File(['one'], 'photo.webp')
const other = new File(['two'], 'photo.webp')
const category = { code: 'OTHER', name: 'Khác', forceBlurFound: false, visionAvailable: true }
const field = () => new FormData(screen.getByTestId('form') as HTMLFormElement).get('visionConsent')

test('only the current photo and category can carry explicit permission', () => {
  const view = (photo: File, code = 'OTHER', blurred = false) => <form data-testid="form">
    <VisionConsent photo={photo} category={{...category, code}} blurred={blurred} />
  </form>
  const { rerender } = render(view(first))
  expect(field()).toBeNull()
  fireEvent.click(screen.getByRole('checkbox', {name: /OpenRouter/}))
  expect(field()).toBe('true')
  rerender(view(other))
  expect(field()).toBeNull()
  fireEvent.click(screen.getByRole('checkbox'))
  rerender(view(other, 'KEYS'))
  expect(field()).toBeNull()
  fireEvent.click(screen.getByRole('checkbox'))
  rerender(view(other, 'KEYS', true))
  expect(screen.queryByRole('checkbox')).toBeNull()
  rerender(view(other, 'KEYS'))
  expect(field()).toBeNull()
})

test('no offer for missing photos, disabled installations or sensitive categories', () => {
  render(<>
    <VisionConsent category={category} />
    <VisionConsent photo={first} category={{...category, visionAvailable: undefined}} />
    <VisionConsent photo={first} category={{...category, forceBlurFound: true}} />
  </>)
  expect(screen.queryByRole('checkbox')).toBeNull()
})
