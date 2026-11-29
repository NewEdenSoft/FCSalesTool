import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'
import { formErrors } from '../../api/client'
import { subscriptionPlanQueryOptions } from '../../api/planner'
import { eyebrow } from '../../components/ui'
import { PlannerInputPanel } from '../../features/planner/PlannerInputPanel'
import { PlanResult } from '../../features/planner/PlanResult'
import { SaveSettingsAction } from '../../features/planner/SaveSettingsAction'
import {
  draftFromSearch,
  needsDefaults,
  searchFromDraft,
  validateSubscriptionSearch,
} from '../../features/planner/subscriptionSearch'
import { useDebouncedDraft } from '../../features/planner/useDebouncedDraft'
import { usePlannerDefaults } from '../../features/planner/usePlannerDefaults'
import { useSaveAsSettings } from '../../features/planner/useSaveAsSettings'
import { fromDraft, type PlannerDraft } from '../../lib/plannerInputs'

export const Route = createFileRoute('/planner/subscription')({
  validateSearch: validateSubscriptionSearch,
  component: SubscriptionPlannerPage,
})

/** DESIGN.md §4 template 3 — Sidebar form + results. */
function SubscriptionPlannerPage() {
  const search = Route.useSearch()
  const navigate = Route.useNavigate()
  const { userId, defaults, retry } = usePlannerDefaults()
  const inForce = draftFromSearch(search, defaults)
  // Until the defaults arrive, the inputs are only known if the URL gives all of them.
  const usesDefaults = needsDefaults(search)
  const known = defaults !== undefined || !usesDefaults
  const [draft, setDraft, commitNow] = useDebouncedDraft(inForce, (edited) => {
    void navigate({ search: searchFromDraft(edited), replace: true, resetScroll: false })
  })
  const plan = useQuery({ ...subscriptionPlanQueryOptions(fromDraft(inForce)), enabled: known })
  const saveAs = useSaveAsSettings(userId, draft)

  function edit(next: PlannerDraft) {
    saveAs.forget()
    setDraft(next)
  }

  function saveSettings() {
    // Into the URL first: the inputs on screen then no longer depend on what the settings are.
    commitNow()
    saveAs.save()
  }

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
        <PlannerInputPanel
          value={known ? draft : undefined}
          errors={{ ...formErrors(plan.error).fields, ...saveAs.fieldErrors }}
          onChange={edit}
          onRetrySettings={usesDefaults ? retry : undefined}
        >
          {(userId || saveAs.sessionEnded) && (
            <SaveSettingsAction
              saving={saveAs.saving}
              saved={saveAs.saved}
              error={saveAs.error}
              sessionEnded={saveAs.sessionEnded}
              onSave={saveSettings}
            />
          )}
        </PlannerInputPanel>
        {/* While the inputs aren't known, there is nothing to show, not even what is cached for the defaults. */}
        <PlanResult
          plan={known ? plan.data : undefined}
          updating={plan.isPlaceholderData}
          error={known ? plan.error : null}
          onRetry={() => void plan.refetch()}
        />
      </div>
    </>
  )
}
