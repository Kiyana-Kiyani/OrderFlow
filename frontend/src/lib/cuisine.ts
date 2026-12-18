import {
  CookingPot,
  Coffee,
  Fish,
  Flame,
  Hamburger,
  Pizza,
  Salad,
  Soup,
  UtensilsCrossed,
  type LucideIcon,
} from 'lucide-react'

export type Cuisine = {
  label: string
  icon: LucideIcon
  tone: string
}

const cuisines: { words: string[]; cuisine: Cuisine }[] = [
  {
    words: ['pizza'],
    cuisine: { label: 'Pizza', icon: Pizza, tone: 'from-orange-100 to-amber-50 text-orange-600' },
  },
  {
    words: ['burger'],
    cuisine: {
      label: 'Burgers',
      icon: Hamburger,
      tone: 'from-amber-100 to-yellow-50 text-amber-700',
    },
  },
  {
    words: ['sushi', 'japan'],
    cuisine: { label: 'Japanese', icon: Fish, tone: 'from-rose-100 to-pink-50 text-rose-600' },
  },
  {
    words: ['bowl', 'salad'],
    cuisine: { label: 'Bowls', icon: Salad, tone: 'from-lime-100 to-green-50 text-green-700' },
  },
  {
    words: ['grill', 'turkish', 'kebab'],
    cuisine: { label: 'Grill', icon: Flame, tone: 'from-red-100 to-orange-50 text-red-600' },
  },
  {
    words: ['vietnam', 'saigon', 'noodle'],
    cuisine: {
      label: 'Vietnamese',
      icon: Soup,
      tone: 'from-emerald-100 to-teal-50 text-emerald-700',
    },
  },
  {
    words: ['curry', 'indian'],
    cuisine: {
      label: 'Indian',
      icon: CookingPot,
      tone: 'from-yellow-100 to-orange-50 text-yellow-700',
    },
  },
  {
    words: ['café', 'cafe', 'coffee', 'cake', 'brunch'],
    cuisine: { label: 'Café', icon: Coffee, tone: 'from-stone-200 to-amber-50 text-stone-700' },
  },
]

const fallback: Cuisine = {
  label: 'Restaurant',
  icon: UtensilsCrossed,
  tone: 'from-cyan-100 to-sky-50 text-cyan-700',
}

export function cuisineOf(name: string, description: string | null = null): Cuisine {
  const text = `${name} ${description ?? ''}`.toLowerCase()
  return (
    cuisines.find(({ words }) => words.some((word) => text.includes(word)))?.cuisine ?? fallback
  )
}
