const storageKey = 'ev-charging.user-id'

export function getUserId(): string {
  const existing = localStorage.getItem(storageKey)
  if (existing) {
    return existing
  }

  const created = crypto.randomUUID()
  localStorage.setItem(storageKey, created)
  return created
}
