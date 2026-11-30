import { describe, expect, it } from 'vitest'
import { ApiError } from '../api/http'
import { translations } from './translations'
import { describeError } from './useI18n'

const t = (key: keyof typeof translations.en): string => translations.en[key]

describe('error messages', () => {
  it('translates backend error codes', () => {
    expect(describeError(new ApiError(409, 'RESERVATION_SLOT_TAKEN', ''), t)).toBe(translations.en['errors.RESERVATION_SLOT_TAKEN'])
  })

  it('falls back to a generic message for unknown codes and non-API errors', () => {
    expect(describeError(new ApiError(418, 'SOMETHING_NEW', ''), t)).toBe(translations.en['errors.UNKNOWN_ERROR'])
    expect(describeError(new Error('boom'), t)).toBe(translations.en['errors.UNKNOWN_ERROR'])
  })

  it('has no empty texts in any language', () => {
    for (const language of Object.values(translations)) {
      for (const text of Object.values(language)) {
        expect(text.trim()).not.toBe('')
      }
    }
  })
})
