import type { ComponentProps } from 'react'
import { panel } from '../../components/ui'
import { PlannerInputFields } from './PlannerInputFields'

/** The planner's inputs, beside the result. Changes apply by themselves; there is nothing to submit. */
export function PlannerInputPanel(props: ComponentProps<typeof PlannerInputFields>) {
  return (
    <section aria-labelledby="planner-inputs-title" className={`${panel.base} min-w-0 flex-[1_1_360px] gap-5`}>
      <h2 id="planner-inputs-title" className="text-h3 font-semibold">
        Your accounts
      </h2>
      <PlannerInputFields {...props} />
    </section>
  )
}
