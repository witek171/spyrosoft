import { useEffect, useState } from 'react'

export type Theme = 'light' | 'dark'

const storageKey = 'ev-charging.theme'

function initialTheme(): Theme {
  return localStorage.getItem(storageKey) === 'dark' ? 'dark' : 'light'
}

export function useTheme() {
  const [theme, setTheme] = useState<Theme>(initialTheme)

  useEffect(() => {
    document.documentElement.dataset.theme = theme
    localStorage.setItem(storageKey, theme)
  }, [theme])

  const toggleTheme = (): void => setTheme((current) => (current === 'dark' ? 'light' : 'dark'))

  return { theme, toggleTheme }
}
