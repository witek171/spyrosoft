import type { CSSProperties } from 'react'

export const axisTick = { fill: 'var(--color-muted)', fontSize: 12 }

export const tooltipContentStyle: CSSProperties = {
  background: 'var(--color-surface-raised)',
  border: '1px solid var(--color-border-strong)',
  borderRadius: 6,
  color: 'var(--color-text)',
  padding: '8px 12px',
}

export const tooltipLabelStyle: CSSProperties = {
  color: 'var(--color-text)',
  fontWeight: 600,
  marginBottom: 4,
}

export const tooltipItemStyle: CSSProperties = {
  color: 'var(--color-text-secondary)',
  padding: '1px 0',
}
