type DateInput = Date | string | number

function toDate(value: DateInput): Date {
  return value instanceof Date ? value : new Date(value)
}

export function formatPercent(value: number, locale: string): string {
  const formatted = new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 }).format(value)
  return `${formatted}%`
}

export function formatDate(
  value: DateInput,
  locale: string,
  options: Intl.DateTimeFormatOptions = { weekday: 'short', day: 'numeric', month: 'short' },
): string {
  return new Intl.DateTimeFormat(locale, options).format(toDate(value))
}

export function formatTime(value: DateInput, locale: string): string {
  return new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }).format(toDate(value))
}

export function formatDateTime(value: DateInput, locale: string): string {
  return `${formatDate(value, locale)}, ${formatTime(value, locale)}`
}

export function userTimeZone(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone
}
