import type { DatesSetArg, EventInput } from '@fullcalendar/core'
import enGbLocale from '@fullcalendar/core/locales/en-gb'
import plLocale from '@fullcalendar/core/locales/pl'
import interactionPlugin, { type DateClickArg } from '@fullcalendar/interaction'
import FullCalendar from '@fullcalendar/react'
import timeGridPlugin from '@fullcalendar/timegrid'
import { useEffect, useRef, useState } from 'react'
import type { Charger } from '../../api/types'
import { ErrorMessage } from '../../components/Feedback'
import { useI18n } from '../../i18n/useI18n'
import { addHours, combineLocalDateTime, isInPast } from '../../lib/dates'
import { chargerLabel } from './draft'
import { useSchedule, type DateRange } from './queries'
import { SlotHoverHighlight } from './SlotHoverHighlight'

function scrollTimeBefore(time: string): string {
  const hour: number = Math.max(0, Number(time.split(':')[0]) - 1)
  return `${String(hour).padStart(2, '0')}:00:00`
}

type Props = {
  charger: Charger | undefined
  selectedDate: string
  selectedTime: string
  durationHours: number
  onSlotSelect: (start: Date) => void
}

export function ReservationCalendar({ charger, selectedDate, selectedTime, durationHours, onSlotSelect }: Props) {
  const { t, language } = useI18n()
  const calendarRef = useRef<FullCalendar>(null)
  const wrapperRef = useRef<HTMLDivElement>(null)
  const selectedFromCalendarRef = useRef<boolean>(false)
  const [range, setRange] = useState<DateRange | null>(null)
  const schedule = useSchedule(charger?.id ?? null, range)

  const selectionStart: Date = combineLocalDateTime(selectedDate, selectedTime)
  const hasSelection: boolean = !Number.isNaN(selectionStart.getTime())

  const events: EventInput[] = (schedule.data ?? []).map((entry) => ({
    id: entry.id,
    start: entry.start,
    end: entry.end,
    title: entry.isMine ? t('calendar.mine') : t('calendar.taken'),
    classNames: [entry.isMine ? 'event-mine' : 'event-taken'],
  }))

  if (hasSelection) {
    events.push({
      id: 'selection',
      start: selectionStart,
      end: addHours(selectionStart, durationHours),
      display: 'background',
      classNames: ['event-selected'],
    })
  }

  useEffect(() => {
    if (!hasSelection) {
      return
    }
    if (selectedFromCalendarRef.current) {
      selectedFromCalendarRef.current = false
      return
    }
    const api = calendarRef.current?.getApi()
    api?.gotoDate(selectedDate)
    api?.scrollToTime(scrollTimeBefore(selectedTime))
  }, [selectedDate, selectedTime, hasSelection])

  const handleDatesSet = (arg: DatesSetArg): void => {
    const next: DateRange = { from: arg.start.toISOString(), to: arg.end.toISOString() }
    setRange((current) => (current?.from === next.from && current.to === next.to ? current : next))
  }

  const handleDateClick = (arg: DateClickArg): void => {
    if (!isInPast(arg.date)) {
      selectedFromCalendarRef.current = true
      onSlotSelect(arg.date)
    }
  }

  return (
    <section className="card calendar-card">
      <div>
        <h2>{t('calendar.title')}</h2>
        {charger && <p className="muted">{chargerLabel(charger)}</p>}
        <p className="muted small">{t('calendar.hint')}</p>
      </div>

      {schedule.isError && <ErrorMessage error={schedule.error} onRetry={() => schedule.refetch()} />}

      <div ref={wrapperRef} className="calendar-wrapper">
        <FullCalendar
          ref={calendarRef}
          initialDate={hasSelection ? selectedDate : undefined}
          plugins={[timeGridPlugin, interactionPlugin]}
          initialView={window.innerWidth < 640 ? 'timeGridDay' : 'timeGridWeek'}
          locale={language === 'pl' ? plLocale : enGbLocale}
          headerToolbar={{ left: 'prev,next today', center: 'title', right: 'timeGridWeek,timeGridDay' }}
          allDaySlot={false}
          slotDuration="00:30:00"
          slotLabelFormat={{ hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }}
          eventTimeFormat={{ hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }}
          height={560}
          nowIndicator
          events={events}
          datesSet={handleDatesSet}
          dateClick={handleDateClick}
        />
        <SlotHoverHighlight containerRef={wrapperRef} />
      </div>

      <div className="legend">
        <span className="legend-item">
          <span className="legend-swatch legend-swatch-selected" />
          {t('calendar.selected')}
        </span>
        <span className="legend-item">
          <span className="legend-swatch event-mine" />
          {t('calendar.mine')}
        </span>
        <span className="legend-item">
          <span className="legend-swatch event-taken" />
          {t('calendar.taken')}
        </span>
      </div>
    </section>
  )
}
