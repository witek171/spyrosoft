import { useQuery } from '@tanstack/react-query'
import { energyApi } from '../../api/energyApi'

export function useEnergyMix() {
  return useQuery({ queryKey: ['energy-mix'], queryFn: energyApi.getEnergyMix })
}

export function useEnergyIntervals() {
  return useQuery({ queryKey: ['energy-intervals'], queryFn: energyApi.getIntervals })
}

export function useChargingWindow(durationHours: number | null) {
  return useQuery({
    queryKey: ['charging-window', durationHours],
    queryFn: () => energyApi.getChargingWindow(durationHours ?? 0),
    enabled: durationHours !== null,
  })
}
