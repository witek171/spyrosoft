const halfHourMs = 30 * 60 * 1000

function pad(value: number): string {
  return String(value).padStart(2, '0')
}

export function toDateInputValue(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

export function toTimeValue(date: Date): string {
  return `${pad(date.getHours())}:${pad(date.getMinutes())}`
}

export function combineLocalDateTime(date: string, time: string): Date {
  return new Date(`${date}T${time}:00`)
}

export function parseDateOnly(value: string): Date {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day)
}

export function isInPast(date: Date): boolean {
  return date.getTime() < Date.now()
}

export function todayInputValue(): string {
  return toDateInputValue(new Date())
}

export function addHours(date: Date, hours: number): Date {
  return new Date(date.getTime() + hours * 60 * 60 * 1000)
}

export function nextHalfHour(now: Date): Date {
  return new Date(Math.ceil((now.getTime() + 1) / halfHourMs) * halfHourMs)
}

export const halfHourTimes: string[] = Array.from({ length: 48 }, (_, index) => {
  const hours = Math.floor(index / 2)
  const minutes = index % 2 === 0 ? 0 : 30
  return `${pad(hours)}:${pad(minutes)}`
})
