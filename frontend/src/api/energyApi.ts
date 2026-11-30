import { request } from './http'
import type { ChargingWindow, EnergyInterval, EnergyMix } from './types'

export const energyApi = {
  getEnergyMix: (): Promise<EnergyMix> => request<EnergyMix>('/api/energy-mix'),

  getIntervals: (): Promise<EnergyInterval[]> => request<EnergyInterval[]>('/api/energy-mix/intervals'),

  getChargingWindow: (durationHours: number): Promise<ChargingWindow> =>
    request<ChargingWindow>(`/api/charging-window?durationHours=${durationHours}`),
}
