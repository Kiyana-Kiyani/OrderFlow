export function OpenBadge({ isActive }: { isActive: boolean }) {
  return (
    <span
      className={
        isActive
          ? 'rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-800'
          : 'rounded-full bg-muted px-2.5 py-0.5 text-xs font-medium text-muted-foreground'
      }
    >
      {isActive ? 'Open' : 'Closed'}
    </span>
  )
}
