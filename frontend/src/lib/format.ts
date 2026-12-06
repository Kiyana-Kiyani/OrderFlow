const euro = new Intl.NumberFormat('en-DE', { style: 'currency', currency: 'EUR' })

export function formatPrice(amount: number) {
  return euro.format(amount)
}

const dateTime = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' })
const time = new Intl.DateTimeFormat('en-GB', { timeStyle: 'short' })

export function formatDateTime(isoDate: string) {
  return dateTime.format(new Date(isoDate))
}

export function formatTime(isoDate: string) {
  return time.format(new Date(isoDate))
}
