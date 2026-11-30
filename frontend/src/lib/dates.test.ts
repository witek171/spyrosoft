import { describe, expect, it } from 'vitest'
import { addHours, combineLocalDateTime, halfHourTimes, nextHalfHour, parseDateOnly, toDateInputValue, toTimeValue } from './dates'

describe('dates', () => {
  it('rounds up to the next full or half hour', () => {
    expect(nextHalfHour(new Date('2026-12-01T10:10:00Z')).toISOString()).toBe('2026-12-01T10:30:00.000Z')
    expect(nextHalfHour(new Date('2026-12-01T10:30:00Z')).toISOString()).toBe('2026-12-01T11:00:00.000Z')
    expect(nextHalfHour(new Date('2026-12-01T23:45:00Z')).toISOString()).toBe('2026-12-02T00:00:00.000Z')
  })

  it('converts form values to a date and back', () => {
    const date = combineLocalDateTime('2026-12-01', '14:30')

    expect(date.toISOString()).toBe('2026-12-01T14:30:00.000Z')
    expect(toDateInputValue(date)).toBe('2026-12-01')
    expect(toTimeValue(date)).toBe('14:30')
  })

  it('parses a date without shifting it to another day', () => {
    expect(toDateInputValue(parseDateOnly('2026-12-31'))).toBe('2026-12-31')
  })

  it('adds hours across midnight', () => {
    expect(addHours(new Date('2026-12-01T22:00:00Z'), 3).toISOString()).toBe('2026-12-02T01:00:00.000Z')
  })

  it('offers every half hour of the day', () => {
    expect(halfHourTimes).toHaveLength(48)
    expect(halfHourTimes[0]).toBe('00:00')
    expect(halfHourTimes[1]).toBe('00:30')
    expect(halfHourTimes[47]).toBe('23:30')
  })
})
