import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  updateCourierProfile,
  vehicleTypes,
  type CourierProfile,
  type VehicleType,
} from '@/api/courier'
import { FieldError } from '@/components/FieldError'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ApiError } from '@/lib/api'

type Props = {
  profile: CourierProfile
  onDone: () => void
}

export function CourierProfileForm({ profile, onDone }: Props) {
  const queryClient = useQueryClient()
  const [name, setName] = useState(profile.name)
  const [vehicleType, setVehicleType] = useState<VehicleType>(profile.vehicleType)

  const save = useMutation({
    mutationFn: () => updateCourierProfile(name.trim(), vehicleType),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['courier', 'profile'] })
      onDone()
    },
  })

  const error = save.error instanceof ApiError ? save.error : null

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    save.mutate()
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-4">
      <div className="flex flex-col gap-2">
        <Label htmlFor="courier-name">Name</Label>
        <Input
          id="courier-name"
          required
          maxLength={100}
          value={name}
          onChange={(e) => setName(e.target.value)}
        />
        <FieldError messages={error?.fieldErrors.Name} />
      </div>
      <div className="flex flex-col gap-2">
        <Label htmlFor="courier-vehicle">Vehicle</Label>
        <select
          id="courier-vehicle"
          value={vehicleType}
          onChange={(e) => setVehicleType(e.target.value as VehicleType)}
          className="h-9 rounded-md border border-input bg-transparent px-3 text-sm shadow-xs"
        >
          {vehicleTypes.map((type) => (
            <option key={type} value={type}>
              {type}
            </option>
          ))}
        </select>
        <FieldError messages={error?.fieldErrors.VehicleType} />
      </div>
      {save.isError && (
        <p role="alert" className="text-sm text-destructive">
          {error?.message ?? 'Something went wrong.'}
        </p>
      )}
      <div className="flex gap-2">
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? 'Saving…' : 'Save'}
        </Button>
        <Button type="button" variant="ghost" onClick={onDone}>
          Cancel
        </Button>
      </div>
    </form>
  )
}
