import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'
import { formErrors } from '../../api/client'
import { subscriptionPlanQueryOptions } from '../../api/planner'
import { eyebrow } from '../../components/ui'
import { PlannerInputPanel } from '../../features/planner/PlannerInputPanel'
import { PlanResult } from '../../features/planner/PlanResult'
import { draftFromSearch, searchFromDraft, validateSubscriptionSearch } from '../../features/planner/subscriptionSearch'
import { useDebouncedDraft } from '../../features/planner/useDebouncedDraft'
import { fromDraft } from '../../lib/plannerInputs'

export const Route = createFileRoute('/planner/subscription')({
  validateSearch: validateSubscriptionSearch,
  component: SubscriptionPlannerPage,
})

/** DESIGN.md §4 template 3 — Sidebar form + results. */
function SubscriptionPlannerPage() {
  const search = Route.useSearch()
  const navigate = Route.useNavigate()
  const inForce = draftFromSearch(search)
  const [draft, setDraft] = useDebouncedDraft(inForce, (edited) => {
    void navigate({ search: searchFromDraft(edited), replace: true, resetScroll: false })
  })
  const plan = useQuery(subscriptionPlanQueryOptions(fromDraft(inForce)))

  return (
    <>
      <header className="flex flex-col gap-3">
        <p className={`${eyebrow} text-ow-plex`}>Planner</p>
        <h1 className="text-h1 font-bold">Subscription Planner</h1>
        <p className="max-w-[60ch] text-body-lg text-ow-muted">
          What covering your accounts on Omega costs today, at list prices and at the prices of recent sales.
        </p>
      </header>
      <div className="flex flex-wrap items-start gap-8">
        <PlannerInputPanel value={draft} errors={formErrors(plan.error).fields} onChange={setDraft} />
        <PlanResult
          plan={plan.data}
          updating={plan.isPlaceholderData}
          error={plan.error}
          onRetry={() => void plan.refetch()}
        />
      </div>
    </>
  )
}
