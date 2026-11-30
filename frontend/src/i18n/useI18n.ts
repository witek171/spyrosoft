import { useContext } from 'react'
import { ApiError } from '../api/http'
import { I18nContext, type I18nContextValue } from './i18nContext'
import { isTranslationKey } from './translations'

export function useI18n(): I18nContextValue {
  const context = useContext(I18nContext)
  if (!context) {
    throw new Error('useI18n must be used inside I18nProvider')
  }
  return context
}

export function describeError(error: unknown, t: I18nContextValue['t']): string {
  const code = error instanceof ApiError ? error.code : 'UNKNOWN_ERROR'
  const key = `errors.${code}`
  return isTranslationKey(key) ? t(key) : t('errors.UNKNOWN_ERROR')
}

export function fuelLabel(fuel: string, t: I18nContextValue['t']): string {
  const key = `fuel.${fuel}`
  return isTranslationKey(key) ? t(key) : fuel
}
