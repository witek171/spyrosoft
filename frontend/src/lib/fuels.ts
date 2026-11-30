export const fuelOrder: string[] = ['wind', 'solar', 'hydro', 'nuclear', 'biomass', 'gas', 'coal', 'imports', 'other']

export function fuelColor(fuel: string): string {
  return fuelOrder.includes(fuel) ? `var(--fuel-${fuel})` : 'var(--fuel-other)'
}

export function sortFuels(fuels: Iterable<string>): string[] {
  const rank = (fuel: string): number => {
    const index = fuelOrder.indexOf(fuel)
    return index === -1 ? fuelOrder.length : index
  }
  return [...new Set(fuels)].sort((a, b) => rank(a) - rank(b) || a.localeCompare(b))
}
