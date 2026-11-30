import type { Reservation } from '../api/types'

function csvCell(value: string | number): string {
  const text = String(value)
  return /[",\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text
}

export function reservationsToCsv(reservations: Reservation[]): string {
  const header: string[] = ['id', 'charger', 'name', 'location', 'start', 'end', 'durationHours', 'status']
  const rows: string[][] = reservations.map((r) => [
    r.id,
    r.charger.code,
    r.charger.name,
    r.charger.location,
    r.start,
    r.end,
    String(r.durationHours),
    r.status,
  ])
  return [header, ...rows].map((row) => row.map(csvCell).join(',')).join('\n')
}

function icsDate(value: string): string {
  return new Date(value).toISOString().replace(/[-:]/g, '').replace(/\.\d{3}/, '')
}

function icsText(value: string): string {
  return value.replace(/\\/g, '\\\\').replace(/([,;])/g, '\\$1').replace(/\n/g, '\\n')
}

export function reservationToIcs(reservation: Reservation, now: Date = new Date()): string {
  return [
    'BEGIN:VCALENDAR',
    'VERSION:2.0',
    'PRODID:-//EV Green Charging//EN',
    'BEGIN:VEVENT',
    `UID:${reservation.id}@ev-green-charging`,
    `DTSTAMP:${icsDate(now.toISOString())}`,
    `DTSTART:${icsDate(reservation.start)}`,
    `DTEND:${icsDate(reservation.end)}`,
    `SUMMARY:${icsText(`EV charging: ${reservation.charger.code} ${reservation.charger.name}`)}`,
    `LOCATION:${icsText(reservation.charger.location)}`,
    'END:VEVENT',
    'END:VCALENDAR',
  ].join('\r\n')
}

export function downloadFile(fileName: string, content: string, mimeType: string): void {
  const url = URL.createObjectURL(new Blob([content], { type: mimeType }))
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.click()
  URL.revokeObjectURL(url)
}
