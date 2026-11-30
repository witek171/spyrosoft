import type { components } from './schema'

type Schemas = components['schemas']

export type FuelShare = Schemas['FuelShareResponse']
export type DailyEnergyMix = Schemas['DailyEnergyMixResponse']
export type EnergyMix = Schemas['EnergyMixResponse']
export type EnergyInterval = Schemas['EnergyIntervalResponse']
export type ChargingWindow = Schemas['ChargingWindowResponse']
export type Charger = Schemas['ChargerResponse']
export type ReservationStatus = Schemas['ReservationStatus']
export type Reservation = Schemas['ReservationResponse']
export type ScheduleEntry = Schemas['ScheduleEntryResponse']
export type CreateReservationRequest = Schemas['CreateReservationRequest']
