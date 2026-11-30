import { useEffect, useState } from 'react'

export function useNow(refreshMs: number = 60_000): number {
  const [now, setNow] = useState<number>(() => Date.now())

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), refreshMs)
    return () => window.clearInterval(timer)
  }, [refreshMs])

  return now
}
