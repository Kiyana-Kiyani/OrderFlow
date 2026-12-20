import { Bike, ChefHat, ShoppingBag, type LucideIcon } from 'lucide-react'
import type { DemoRole } from '@/api/auth'

export type DemoRoleInfo = {
  role: DemoRole
  label: string
  icon: LucideIcon
  home: string
  text: string
  nextStep: string
}

export const demoRoles: DemoRoleInfo[] = [
  {
    role: 'Customer',
    label: 'Customer',
    icon: ShoppingBag,
    home: '/restaurants',
    text: 'Order food and follow it live.',
    nextStep: 'Place an order, then switch to Restaurant owner to accept it.',
  },
  {
    role: 'Owner',
    label: 'Restaurant owner',
    icon: ChefHat,
    home: '/owner',
    text: 'Accept orders and mark them ready.',
    nextStep: 'Open a restaurant, accept the new order and mark it ready. Then switch to Courier.',
  },
  {
    role: 'Courier',
    label: 'Courier',
    icon: Bike,
    home: '/courier',
    text: 'Pick up orders and deliver them.',
    nextStep: 'Go online, accept the job, pick it up and deliver it.',
  },
]

export function demoRoleOf(roles: readonly string[]): DemoRoleInfo | undefined {
  return demoRoles.find((info) => roles.includes(info.role))
}
