import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Text, Tooltip, XAxis, YAxis } from 'recharts'
import type { DailyEnergyMix } from '../../api/types'
import { fuelLabel, useI18n } from '../../i18n/useI18n'
import { axisTick, tooltipContentStyle, tooltipItemStyle, tooltipLabelStyle } from '../../lib/chartTheme'
import { formatPercent } from '../../lib/format'
import { fuelColor, sortFuels } from '../../lib/fuels'

type Props = {
  days: DailyEnergyMix[]
  labels: string[]
}

type ChartRow = Record<string, string | number>

type DayTickProps = {
  x?: number | string
  y?: number | string
  width?: number | string
  visibleTicksCount?: number
  payload?: { value?: string | number }
}

function DayTick({ x = 0, y = 0, width = 0, visibleTicksCount = 1, payload }: DayTickProps) {
  const columnWidth: number = Number(width) / Math.max(visibleTicksCount, 1)

  return (
    <Text
      x={Number(x)}
      y={Number(y) + 4}
      width={Math.max(columnWidth - 8, 48)}
      textAnchor="middle"
      verticalAnchor="start"
      fill="var(--color-text-secondary)"
      fontSize={axisTick.fontSize}
    >
      {String(payload?.value ?? '')}
    </Text>
  )
}

export function EnergyMixChart({ days, labels }: Props) {
  const { t, locale } = useI18n()
  const fuels: string[] = sortFuels(days.flatMap((day) => day.mix.map((share) => share.fuel)))
  const data: ChartRow[] = days.map((day, index) => ({
    label: labels[index],
    ...Object.fromEntries(day.mix.map((share) => [share.fuel, share.percentage])),
  }))

  return (
    <ResponsiveContainer width="100%" height={320}>
      <BarChart data={data} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
        <CartesianGrid vertical={false} stroke="var(--color-border)" />
        <XAxis dataKey="label" interval={0} height={44} tick={(props) => <DayTick {...props} />} tickLine={false} axisLine={false} />
        <YAxis
          domain={[0, 100]}
          ticks={[0, 25, 50, 75, 100]}
          allowDataOverflow
          unit="%"
          tick={axisTick}
          tickLine={false}
          axisLine={false}
          width={52}
        />
        <Tooltip
          formatter={(value, name) => [formatPercent(Number(value), locale), fuelLabel(String(name), t)]}
          contentStyle={tooltipContentStyle}
          labelStyle={tooltipLabelStyle}
          itemStyle={tooltipItemStyle}
          cursor={{ fill: 'var(--color-hover)' }}
        />
        <Legend
          itemSorter={null}
          iconType="circle"
          iconSize={9}
          formatter={(name) => <span className="legend-text">{fuelLabel(String(name), t)}</span>}
        />
        {fuels.map((fuel) => (
          <Bar
            key={fuel}
            dataKey={fuel}
            stackId="mix"
            fill={fuelColor(fuel)}
            stroke="var(--color-surface)"
            strokeWidth={2}
            maxBarSize={112}
          />
        ))}
      </BarChart>
    </ResponsiveContainer>
  )
}
