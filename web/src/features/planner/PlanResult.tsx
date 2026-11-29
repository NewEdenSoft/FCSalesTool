import { useState } from 'react'
import { rowKey, type SubscriptionPlan } from '../../api/planner'
import { ApiError, formErrors } from '../../api/client'
import { FormError, LoadError } from '../../components/forms'
import { panel } from '../../components/ui'
import { AccountPlanList } from './AccountPlanList'
import { PriceComparisonCard } from './PriceComparisonCard'
import { StoreCheckList } from './StoreCheckList'

interface PlanResultProps {
  plan: SubscriptionPlan | undefined
  /** `plan` still belongs to the previous inputs. */
  updating: boolean
  error: Error | null
  onRetry: () => void
}

/** The results column: the comparison and the shopping lists behind it, or why there are none. */
export function PlanResult({ plan, updating, error, onRetry }: PlanResultProps) {
  const [selectedKey, setSelectedKey] = useState('now')
  const covered = plan?.rows.filter((r) => r.coverable) ?? []
  // The chosen row, or the first ("now") when this plan has no shopping lists for it.
  const row = covered.find((r) => rowKey(r) === selectedKey) ?? covered[0]

  return (
    <div className="flex min-w-0 flex-[999_1_560px] flex-col gap-6">
      {/* Always present, so screen readers announce the figures when they change. */}
      <div aria-live="polite">
        {plan && row ? (
          <PriceComparisonCard
            rows={plan.rows}
            selectedKey={rowKey(row)}
            onSelect={setSelectedKey}
            updating={updating}
          />
        ) : (
          !error && (
            <div className={panel.base}>
              <p className="text-ow-muted">Working out your plan…</p>
            </div>
          )
        )}
      </div>
      {plan && <StoreCheckList plan={plan} />}
      {error && <PlanError error={error} onRetry={onRetry} />}
      {row && <AccountPlanList row={row} />}
    </div>
  )
}

function PlanError({ error, onRetry }: { error: Error; onRetry: () => void }) {
  // What the API refuses it explains; anything else may work on another try.
  const refused = error instanceof ApiError && error.status < 500

  return (
    <div className={panel.base}>
      {refused ? (
        // Field errors show next to their inputs; this says where to look.
        <FormError message={formErrors(error).form ?? 'Check the marked inputs to see a plan.'} />
      ) : (
        <LoadError message="Your plan couldn't be loaded." onRetry={onRetry} />
      )}
    </div>
  )
}
