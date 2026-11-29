import { SelectField, TextField } from '../../components/forms'
import { CURRENCIES, type Currency } from '../../lib/format'
import { PLANNER_BOUNDS, type PlannerDraft } from '../../lib/plannerInputs'

interface PlannerInputFieldsProps {
  value: PlannerDraft
  /** Messages keyed by input name, as in the API's validation problem. */
  errors?: Partial<Record<keyof PlannerDraft, string>>
  onChange: (value: PlannerDraft) => void
}

const { accountCount, months, plexOnHand } = PLANNER_BOUNDS

/** The four planner inputs. Controlled: the form around it decides what a change does. */
export function PlannerInputFields({ value, errors = {}, onChange }: PlannerInputFieldsProps) {
  const change = (patch: Partial<PlannerDraft>) => onChange({ ...value, ...patch })

  return (
    <>
      <SelectField
        label="Planner currency"
        helper="Plans use only prices in this currency."
        value={value.currency}
        onChange={(e) => change({ currency: e.target.value as Currency })}
        error={errors.currency}
      >
        {CURRENCIES.map((currency) => (
          <option key={currency} value={currency}>
            {currency}
          </option>
        ))}
      </SelectField>
      <TextField
        label="Number of accounts"
        type="number"
        inputMode="numeric"
        min={accountCount.min}
        max={accountCount.max}
        step={1}
        helper={`Accounts to keep on Omega, from ${accountCount.min} to ${accountCount.max}.`}
        value={value.accountCount}
        onChange={(e) => change({ accountCount: e.target.value })}
        error={errors.accountCount}
      />
      <TextField
        label="Months of Omega per account"
        type="number"
        inputMode="numeric"
        min={months.min}
        max={months.max}
        step={1}
        helper={`The same for every account, from ${months.min} to ${months.max}. A month is 30 days.`}
        value={value.months}
        onChange={(e) => change({ months: e.target.value })}
        error={errors.months}
      />
      <TextField
        label="PLEX on hand"
        type="number"
        inputMode="numeric"
        min={plexOnHand.min}
        max={plexOnHand.max}
        step={1}
        helper="PLEX you already hold."
        value={value.plexOnHand}
        onChange={(e) => change({ plexOnHand: e.target.value })}
        error={errors.plexOnHand}
      />
    </>
  )
}
