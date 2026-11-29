import type { ComponentProps, ReactNode } from 'react'
import { LoadError } from '../../components/forms'
import { panel } from '../../components/ui'
import { PlannerInputFields } from './PlannerInputFields'

type FieldsProps = ComponentProps<typeof PlannerInputFields>

interface PlannerInputPanelProps extends Omit<FieldsProps, 'value'> {
  /** Undefined while the settings the inputs start from are loading. */
  value: FieldsProps['value'] | undefined
  /** Set when saved settings couldn't be loaded and the inputs started from the defaults. */
  onRetrySettings?: () => void
  /** What can be done with the inputs, shown under them. */
  children?: ReactNode
}

/** The planner's inputs, beside the result. Changes apply by themselves; there is nothing to submit. */
export function PlannerInputPanel({ value, onRetrySettings, children, ...fields }: PlannerInputPanelProps) {
  return (
    <section aria-labelledby="planner-inputs-title" className={`${panel.base} min-w-0 flex-[1_1_360px] gap-5`}>
      <h2 id="planner-inputs-title" className="text-h3 font-semibold">
        Your accounts
      </h2>
      {onRetrySettings && (
        <LoadError message="Your settings couldn't be loaded, so the defaults are used." onRetry={onRetrySettings} />
      )}
      {value ? (
        <>
          <PlannerInputFields value={value} {...fields} />
          {children}
        </>
      ) : (
        <p className="text-ow-muted">Loading your inputs…</p>
      )}
    </section>
  )
}
