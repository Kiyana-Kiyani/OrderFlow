const euro = new Intl.NumberFormat('en-DE', { style: 'currency', currency: 'EUR' })

export function formatPrice(amount: number) {
  return euro.format(amount)
}
