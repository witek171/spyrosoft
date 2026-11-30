import { NavLink, Outlet } from 'react-router'
import type { Language } from '../i18n/translations'
import { useI18n } from '../i18n/useI18n'
import { useTheme } from '../lib/useTheme'

const languages: Language[] = ['pl', 'en']

export function Layout() {
  const { t, language, setLanguage } = useI18n()
  const { theme, toggleTheme } = useTheme()

  return (
    <div className="app">
      <header className="header">
        <div className="container header-inner">
          <NavLink to="/" className="brand">
            {t('app.name')}
          </NavLink>

          <nav className="nav">
            <NavLink to="/" end>
              {t('nav.energy')}
            </NavLink>
            <NavLink to="/reservations">{t('nav.reservations')}</NavLink>
          </nav>

          <div className="header-actions">
            <div className="language-switch" role="group" aria-label={t('header.language')}>
              {languages.map((code) => (
                <button
                  key={code}
                  type="button"
                  className={code === language ? 'active' : undefined}
                  aria-pressed={code === language}
                  onClick={() => setLanguage(code)}
                >
                  {code.toUpperCase()}
                </button>
              ))}
            </div>
            <button type="button" className="button button-small" onClick={toggleTheme}>
              {theme === 'dark' ? t('header.lightMode') : t('header.darkMode')}
            </button>
          </div>
        </div>
      </header>

      <main className="container main">
        <Outlet />
      </main>

      <footer className="footer">
        <div className="container muted small">{t('footer.source')}</div>
      </footer>
    </div>
  )
}
