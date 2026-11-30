import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { I18nContext, type I18nContextValue, type TranslationParams } from './i18nContext'
import { translations, type Language } from './translations'

const storageKey = 'ev-charging.language'

function detectLanguage(): Language {
  const stored = localStorage.getItem(storageKey)
  if (stored === 'pl' || stored === 'en') {
    return stored
  }
  return navigator.language.toLowerCase().startsWith('pl') ? 'pl' : 'en'
}

function interpolate(text: string, params?: TranslationParams): string {
  if (!params) {
    return text
  }
  return text.replace(/\{(\w+)\}/g, (match: string, name: string) => (name in params ? String(params[name]) : match))
}

type Props = {
  children: ReactNode
  initialLanguage?: Language
}

export function I18nProvider({ children, initialLanguage }: Props) {
  const [language, setLanguageState] = useState<Language>(() => initialLanguage ?? detectLanguage())

  useEffect(() => {
    document.documentElement.lang = language
  }, [language])

  const setLanguage = useCallback((next: Language) => {
    localStorage.setItem(storageKey, next)
    setLanguageState(next)
  }, [])

  const value = useMemo<I18nContextValue>(
    () => ({
      language,
      locale: language === 'pl' ? 'pl-PL' : 'en-GB',
      setLanguage,
      t: (key, params) => interpolate(translations[language][key], params),
    }),
    [language, setLanguage],
  )

  return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>
}
