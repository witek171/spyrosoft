import { Area, AreaChart, CartesianGrid, ReferenceArea, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { ChargingWindow } from '../../api/types'
import { ErrorMessage, Loading } from '../../components/Feedback'
import { useI18n } from '../../i18n/useI18n'
import { axisTick, tooltipContentStyle, tooltipItemStyle, tooltipLabelStyle } from '../../lib/chartTheme'
import { formatDate, formatDateTime, formatPercent, formatTime } from '../../lib/format'
import { useEnergyIntervals } from './queries'

type Props = {
  highlight?: ChargingWindow
}

type Point = {
  time: number
  clean: number
}

export function CleanEnergyTimeline({ highlight }: Props) {
  const { t, locale } = useI18n()
  const intervals = useEnergyIntervals()

  if (intervals.isPending) {
    return <Loading />
  }

  if (intervals.isError) {
    return <ErrorMessage error={intervals.error} onRetry={() => intervals.refetch()} />
  }

  const data: Point[] = intervals.data.map((interval) => ({
    time: Date.parse(interval.from),
    clean: interval.cleanEnergyPercentage,
  }))
  const ticks: number[] = data
    .filter((point) => {
      const date = new Date(point.time)
      return date.getMinutes() === 0 && date.getHours() % 6 === 0
    })
    .map((point) => point.time)

  const formatTick = (value: number): string => {
    const date = new Date(value)
    return date.getHours() === 0 && date.getMinutes() === 0 ? formatDate(date, locale) : formatTime(date, locale)
  }

  return (
    <div>
      <h3>{t('window.timelineTitle')}</h3>
      {highlight && <p className="muted small">{t('window.timelineHint')}</p>}
      <ResponsiveContainer width="100%" height={260}>
        <AreaChart data={data} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
          <CartesianGrid vertical={false} stroke="var(--color-border)" />
          <XAxis
            dataKey="time"
            type="number"
            scale="time"
            domain={['dataMin', 'dataMax']}
            ticks={ticks}
            tickFormatter={formatTick}
            tick={axisTick}
            tickLine={false}
            axisLine={{ stroke: 'var(--color-border-strong)' }}
          />
          <YAxis
            domain={[0, 100]}
            ticks={[0, 25, 50, 75, 100]}
            unit="%"
            tick={axisTick}
            tickLine={false}
            axisLine={false}
            width={52}
          />
          <Tooltip
            labelFormatter={(value) => formatDateTime(Number(value), locale)}
            formatter={(value) => [formatPercent(Number(value), locale), t('window.cleanShare')]}
            contentStyle={tooltipContentStyle}
            labelStyle={tooltipLabelStyle}
            itemStyle={tooltipItemStyle}
            cursor={{ stroke: 'var(--color-border-strong)', strokeWidth: 1 }}
          />
          {highlight && (
            <ReferenceArea
              x1={Date.parse(highlight.start)}
              x2={Date.parse(highlight.end)}
              fill="var(--color-primary)"
              fillOpacity={0.12}
              stroke="var(--color-primary)"
              strokeOpacity={0.55}
              strokeDasharray="4 3"
            />
          )}
          <Area
            type="monotone"
            dataKey="clean"
            stroke="var(--color-primary)"
            strokeWidth={2}
            fill="var(--color-primary)"
            fillOpacity={0.12}
            activeDot={{ r: 4, stroke: 'var(--color-surface)', strokeWidth: 2, fill: 'var(--color-primary)' }}
          />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  )
}
