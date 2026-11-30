import { useI18n } from '../i18n/useI18n'
import { ChargingWindowFinder } from '../features/energy/ChargingWindowFinder'
import { EnergyMixOverview } from '../features/energy/EnergyMixOverview'

export function EnergyPage() {
  const { t } = useI18n()

  return (
    <div className="stack-lg">
      <header className="page-header">
        <h1>{t('energy.title')}</h1>
        <p className="muted">{t('energy.description')}</p>
      </header>
      <EnergyMixOverview />
      <ChargingWindowFinder />
    </div>
  )
}
