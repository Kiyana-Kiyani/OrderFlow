import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { toggleAvailability, useCourierProfile, type CourierProfile } from '@/api/courier'
import { AvailableJobs } from '@/components/AvailableJobs'
import { CourierProfileForm } from '@/components/CourierProfileForm'
import { MyDeliveries } from '@/components/MyDeliveries'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { ApiError } from '@/lib/api'
import { useShareLocation, type LocationState } from '@/realtime/useShareLocation'
import { useAuthOptions } from '@/api/auth'
import { useAuth } from '@/auth/AuthContext'

export function CourierDashboardPage() {
  const { data: profile, isPending, isError, error, refetch } = useCourierProfile()

  return (
    <section className="py-12">
      <h1 className="text-2xl font-semibold">Deliveries</h1>

      <div className="mt-6">
        {isPending ? (
          <Skeleton className="h-32 max-w-md" />
        ) : isError ? (
          error instanceof ApiError && error.status === 404 ? (
            <p className="text-muted-foreground">
              Your courier profile is not set up yet. Please contact an admin.
            </p>
          ) : (
            <div className="flex flex-col items-start gap-3">
              <p className="text-destructive">Could not load your profile.</p>
              <Button variant="outline" onClick={() => refetch()}>
                Try again
              </Button>
            </div>
          )
        ) : (
          <div className="grid gap-8">
            <AvailabilityCard profile={profile} />
            <div>
              <h2 className="text-lg font-semibold">My deliveries</h2>
              <div className="mt-4">
                <MyDeliveries />
              </div>
            </div>
            <div>
              <h2 className="text-lg font-semibold">Available jobs</h2>
              <div className="mt-4">
                <AvailableJobs isOnline={profile.isAvailable} />
              </div>
            </div>
          </div>
        )}
      </div>
    </section>
  )
}

const locationMessages: Record<LocationState, string> = {
  off: 'Location is not shared while you are offline.',
  waiting: 'Getting your location…',
  sharing: 'Sharing your location, so new jobs near you show up live.',
  blocked: 'Location is blocked. Allow it in your browser to get live jobs near you.',
  unsupported: 'This browser cannot share location. The job list still refreshes every 30 seconds.',
}

function AvailabilityCard({ profile }: { profile: CourierProfile }) {
  const queryClient = useQueryClient()
  const { user } = useAuth()
  const { data: options } = useAuthOptions()
  const demoPoint = user?.isDemo ? options?.demoCourierLocation : undefined
  const location = useShareLocation(
    profile.isAvailable && (!user?.isDemo || demoPoint !== undefined),
    demoPoint,
  )
  const [isEditing, setIsEditing] = useState(false)
  const toggle = useMutation({
    mutationFn: toggleAvailability,
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['courier', 'profile'] }),
  })

  return (
    <Card className="max-w-md">
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          {profile.name}
          <span
            className={
              profile.isAvailable
                ? 'rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-800'
                : 'rounded-full bg-muted px-2.5 py-0.5 text-xs font-medium text-muted-foreground'
            }
          >
            {profile.isAvailable ? 'Available' : 'Offline'}
          </span>
        </CardTitle>
        <CardDescription>Vehicle: {profile.vehicleType}</CardDescription>
        <p className="text-sm text-muted-foreground">
          {user?.isDemo && location !== 'off'
            ? 'In the demo, your position is a sample point in central Berlin, so your real location is never shared.'
            : locationMessages[location]}
        </p>
      </CardHeader>
      <CardContent>
        {isEditing ? (
          <CourierProfileForm profile={profile} onDone={() => setIsEditing(false)} />
        ) : (
          <div className="flex gap-2">
            <Button
              variant={profile.isAvailable ? 'outline' : 'default'}
              disabled={toggle.isPending}
              onClick={() => toggle.mutate()}
            >
              {profile.isAvailable ? 'Go offline' : 'Go online'}
            </Button>
            <Button
              variant="ghost"
              disabled={user?.isDemo}
              title={
                user?.isDemo
                  ? 'Locked in the demo. Real couriers can edit their profile.'
                  : undefined
              }
              onClick={() => setIsEditing(true)}
            >
              Edit profile
            </Button>
          </div>
        )}
        {toggle.isError && (
          <p role="alert" className="mt-2 text-sm text-destructive">
            {toggle.error instanceof ApiError ? toggle.error.message : 'Something went wrong.'}
          </p>
        )}
      </CardContent>
    </Card>
  )
}
