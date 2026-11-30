import { createContext } from 'react'
import type { Language, TranslationKey } from './translations'

export type TranslationParams = Record<string, string | number>

export type I18nContextValue = {
  language: Language
  locale: string
  setLanguage: (language: Language) => void
  t: (key: TranslationKey, params?: TranslationParams) => string
}

export const I18nContext = createContext<I18nContextValue | null>(null)
