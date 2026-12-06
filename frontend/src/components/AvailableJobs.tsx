import { useMutation, useQueryClient } from '@tanstack/react-query'
import { acceptJob, useAvailableJobs, type AvailableJob } from '@/api/courier'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { ApiError } from '@/lib/api'
import { formatPrice, formatTime } from '@/lib/format'

export function AvailableJobs({ isOnline }: { isOnline: boolean }) {
  const { data: jobs, isPending, isError, refetch } = useAvailableJobs(isOnline)

  if (!isOnline) {
    return <p className="text-muted-foreground">Go online to see jobs near you.</p>
  }

  if (isPending) {
    return (
      <div className="grid gap-3">
        {[1, 2].map((n) => (
          <Skeleton key={n} className="h-24" />
        ))}
      </div>
    )
  }

  if (isError) {
    return (
      <div className="flex flex-col items-start gap-3">
        <p className="text-destructive">Could not load jobs.</p>
        <Button variant="outline" onClick={() => refetch()}>
          Try again
        </Button>
      </div>
    )
  }

  if (jobs.length === 0) {
    return <p className="text-muted-foreground">No jobs right now.</p>
  }

  return (
    <ul className="grid gap-3">
      {jobs.map((job) => (
        <li key={job.orderId}>
          <JobCard job={job} />
        </li>
      ))}
    </ul>
  )
}

function JobCard({ job }: { job: AvailableJob }) {
  const queryClient = useQueryClient()
  const accept = useMutation({
    mutationFn: () => acceptJob(job.orderId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['courier'] }),
  })

  const alreadyTaken = accept.error instanceof ApiError && accept.error.status === 409

  return (
    <Card>
      <CardContent className="flex flex-wrap items-center justify-between gap-4">
        <div className="grid gap-1 text-sm">
          <p className="text-base font-medium">{job.restaurantName}</p>
          <p>
            <span className="text-muted-foreground">Pick up: </span>
            {job.restaurantAddress}
          </p>
          <p>
            <span className="text-muted-foreground">Deliver to: </span>
            {job.customerAddress}
          </p>
          <p className="text-muted-foreground">
            Ordered {formatTime(job.createdAtUtc)} · {formatPrice(job.totalAmount)}
          </p>
        </div>
        <Button disabled={accept.isPending} onClick={() => accept.mutate()}>
          {accept.isPending ? 'Accepting…' : 'Accept'}
        </Button>
        {accept.isError && (
          <p role="alert" className="w-full text-sm text-destructive">
            {alreadyTaken
              ? 'Another courier already took this job.'
              : accept.error instanceof ApiError
                ? accept.error.message
                : 'Something went wrong.'}
          </p>
        )}
      </CardContent>
    </Card>
  )
}
