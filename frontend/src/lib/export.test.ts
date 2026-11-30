import { describe, expect, it } from 'vitest'
import { chargers, reservation } from '../test/fixtures'
import { reservationsToCsv, reservationToIcs } from './export'

describe('export', () => {
  it('creates CSV with a header and quotes values containing commas', () => {
    const csv = reservationsToCsv([reservation()])
    const [header, row] = csv.split('\n')

    expect(header).toBe('id,charger,name,location,start,end,durationHours,status')
    expect(row).toContain('LDN-01')
    expect(row).toContain('"Goods Way, London"')
    expect(row).toContain('2026-12-02T14:00:00Z,2026-12-02T16:00:00Z,2,Active')
  })

  it('creates an iCalendar event in UTC', () => {
    const ics = reservationToIcs(reservation({ charger: chargers[1] }), new Date('2026-12-01T09:00:00Z'))
    const lines = ics.split('\r\n')

    expect(lines[0]).toBe('BEGIN:VCALENDAR')
    expect(lines).toContain('DTSTART:20261202T140000Z')
    expect(lines).toContain('DTEND:20261202T160000Z')
    expect(lines).toContain('DTSTAMP:20261201T090000Z')
    expect(lines).toContain('LOCATION:Ducie Street\\, Manchester')
    expect(lines.at(-1)).toBe('END:VCALENDAR')
  })
})
