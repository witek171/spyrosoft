import type { Charger, ChargingWindow, EnergyInterval, EnergyMix, Reservation } from '../api/types'

export const chargers: Charger[] = [
  { id: 1, code: 'LDN-01', name: "London King's Cross", location: 'Goods Way, London', powerKw: 150, connectorType: 'CCS2' },
  { id: 2, code: 'MAN-01', name: 'Manchester Piccadilly', location: 'Ducie Street, Manchester', powerKw: 22, connectorType: 'Type 2' },
]

export const energyMix: EnergyMix = {
  days: [
    {
      date: '2026-12-01',
      cleanEnergyPercentage: 45.5,
      mix: [
        { fuel: 'gas', percentage: 40, isClean: false },
        { fuel: 'wind', percentage: 30.5, isClean: true },
        { fuel: 'nuclear', percentage: 15, isClean: true },
        { fuel: 'imports', percentage: 14.5, isClean: false },
      ],
      intervalCount: 48,
      expectedIntervalCount: 48,
      isComplete: true,
    },
    {
      date: '2026-12-02',
      cleanEnergyPercentage: 72.3,
      mix: [
        { fuel: 'wind', percentage: 60, isClean: true },
        { fuel: 'nuclear', percentage: 12.3, isClean: true },
        { fuel: 'gas', percentage: 27.7, isClean: false },
      ],
      intervalCount: 48,
      expectedIntervalCount: 48,
      isComplete: true,
    },
    {
      date: '2026-12-03',
      cleanEnergyPercentage: 60,
      mix: [
        { fuel: 'wind', percentage: 60, isClean: true },
        { fuel: 'gas', percentage: 40, isClean: false },
      ],
      intervalCount: 42,
      expectedIntervalCount: 48,
      isComplete: false,
    },
  ],
  cleanestDate: '2026-12-02',
}

export const energyIntervals: EnergyInterval[] = [
  { from: '2026-12-02T00:00:00Z', to: '2026-12-02T00:30:00Z', cleanEnergyPercentage: 70, mix: [] },
  { from: '2026-12-02T00:30:00Z', to: '2026-12-02T01:00:00Z', cleanEnergyPercentage: 80, mix: [] },
]

export function chargingWindow(durationHours: number): ChargingWindow {
  return {
    durationHours,
    start: '2026-12-02T01:30:00Z',
    end: new Date(Date.parse('2026-12-02T01:30:00Z') + durationHours * 3_600_000).toISOString(),
    cleanEnergyPercentage: 81.25,
    searchFrom: '2026-12-02T00:00:00Z',
    searchTo: '2026-12-04T00:00:00Z',
  }
}

export function reservation(overrides: Partial<Reservation> = {}): Reservation {
  return {
    id: 'a1b2c3d4-0000-0000-0000-000000000001',
    charger: chargers[0],
    start: '2026-12-02T14:00:00Z',
    end: '2026-12-02T16:00:00Z',
    durationHours: 2,
    status: 'Active',
    createdAt: '2026-12-01T09:00:00Z',
    cancelledAt: null,
    ...overrides,
  }
}
