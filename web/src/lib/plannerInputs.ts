import type { Currency } from './format'

/** What a Subscription Planner question is made of; also what a user saves as their settings. */
export interface PlannerInputs {
  currency: Currency
  accountCount: number
  /** Months of Omega needed per account. */
  months: number
  plexOnHand: number
}

/** The built-in inputs of anyone who hasn't saved their own; the API has the same ones. */
export const DEFAULT_PLANNER_INPUTS: PlannerInputs = { currency: 'USD', accountCount: 1, months: 12, plexOnHand: 0 }

/** The bounds the API enforces (docs/PLAN.md §5.1). */
export const PLANNER_BOUNDS = {
  accountCount: { min: 1, max: 50 },
  months: { min: 1, max: 36 },
  plexOnHand: { min: 0, max: 1_000_000_000 },
} as const

/** Planner inputs while they are being edited: number fields hold their text. */
export interface PlannerDraft {
  currency: Currency
  accountCount: string
  months: string
  plexOnHand: string
}

export const toDraft = (inputs: PlannerInputs): PlannerDraft => ({
  currency: inputs.currency,
  accountCount: String(inputs.accountCount),
  months: String(inputs.months),
  plexOnHand: String(inputs.plexOnHand),
})

/** Planner inputs the API hasn't validated yet; `null` is an empty field. */
export interface UncheckedPlannerInputs {
  currency: Currency
  accountCount: number | null
  months: number | null
  plexOnHand: number | null
}

/** What a draft asks the API for. The API validates it; an empty field goes as `null` ("required"). */
export const fromDraft = (draft: PlannerDraft): UncheckedPlannerInputs => ({
  currency: draft.currency,
  accountCount: numberOrNull(draft.accountCount),
  months: numberOrNull(draft.months),
  plexOnHand: numberOrNull(draft.plexOnHand),
})

const numberOrNull = (text: string) => (text.trim() === '' ? null : Number(text))

/** Equal for drafts that ask the API for the same thing. */
export const draftKey = (draft: PlannerDraft) => JSON.stringify(fromDraft(draft))
