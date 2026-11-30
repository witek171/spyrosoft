import { ErrorMessage, Loading } from '../../components/Feedback'
import { useI18n } from '../../i18n/useI18n'
import { DayCard } from './DayCard'
import { EnergyMixChart } from './EnergyMixChart'
import { useEnergyMix } from './queries'

export function EnergyMixOverview() {
  const { t } = useI18n()
  const energyMix = useEnergyMix()

  if (energyMix.isPending) {
    return <Loading />
  }

  if (energyMix.isError) {
    return <ErrorMessage error={energyMix.error} onRetry={() => energyMix.refetch()} />
  }

  const { days, cleanestDate } = energyMix.data
  const labels: string[] = [t('energy.today'), t('energy.tomorrow'), t('energy.dayAfterTomorrow')]

  return (
    <>
      <div className="day-grid">
        {days.map((day, index) => (
          <DayCard key={day.date} day={day} label={labels[index] ?? day.date} isCleanest={day.date === cleanestDate} />
        ))}
      </div>

      <section className="card">
        <h2>{t('energy.mixTitle')}</h2>
        <EnergyMixChart days={days} labels={labels} />
      </section>
    </>
  )
}
