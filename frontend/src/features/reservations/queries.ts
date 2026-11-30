import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { reservationsApi } from '../../api/reservationsApi'
import type { CreateReservationRequest } from '../../api/types'

export type DateRange = {
  from: string
  to: string
}

const reservationsKey = ['reservations'] as const

export function useChargers() {
  return useQuery({ queryKey: ['chargers'], queryFn: reservationsApi.getChargers, staleTime: Infinity })
}

export function useMyReservations() {
  return useQuery({ queryKey: [...reservationsKey, 'mine'], queryFn: reservationsApi.getMyReservations })
}

export function useSchedule(chargerId: number | null, range: DateRange | null) {
  return useQuery({
    queryKey: [...reservationsKey, 'schedule', chargerId, range?.from, range?.to],
    queryFn: () => reservationsApi.getSchedule({ chargerId: chargerId ?? 0, from: range?.from ?? '', to: range?.to ?? '' }),
    enabled: chargerId !== null && range !== null,
  })
}

export function useCreateReservation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: CreateReservationRequest) => reservationsApi.create(body),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: reservationsKey }),
  })
}

export function useCancelReservation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => reservationsApi.cancel(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: reservationsKey }),
  })
}
