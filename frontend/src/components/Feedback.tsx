import { describeError, useI18n } from '../i18n/useI18n'

export function Loading() {
  const { t } = useI18n()
  return (
    <p className="muted" role="status">
      {t('common.loading')}
    </p>
  )
}

type ErrorMessageProps = {
  error: unknown
  onRetry?: () => void
}

export function ErrorMessage({ error, onRetry }: ErrorMessageProps) {
  const { t } = useI18n()
  return (
    <div className="alert alert-error" role="alert">
      <span>{describeError(error, t)}</span>
      {onRetry && (
        <button type="button" className="button button-small" onClick={onRetry}>
          {t('common.retry')}
        </button>
      )}
    </div>
  )
}
