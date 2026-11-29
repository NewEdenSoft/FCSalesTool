import { CURRENCIES, type Currency } from '../../lib/format'
import {
  DEFAULT_PLANNER_INPUTS,
  fromDraft,
  type PlannerDraft,
  type PlannerInputs,
} from '../../lib/plannerInputs'

/**
 * The Subscription Planner's search params. A missing one takes its default, and `''` is a field left empty.
 * Numbers outside the allowed range are kept, so the API can say what is wrong with them.
 */
export interface SubscriptionSearch {
  currency?: Currency
  accountCount?: number | ''
  months?: number | ''
  plexOnHand?: number | ''
}

/** Drops whatever isn't a value of its input. */
export function validateSubscriptionSearch(search: Record<string, unknown>): SubscriptionSearch {
  return {
    currency: CURRENCIES.find((currency) => currency === search.currency),
    accountCount: numberParam(search.accountCount),
    months: numberParam(search.months),
    plexOnHand: numberParam(search.plexOnHand),
  }
}

const numberParam = (value: unknown) =>
  value === '' || (typeof value === 'number' && Number.isFinite(value)) ? value : undefined

/** Whether the URL leaves any input to the defaults. */
export const needsDefaults = ({ currency, accountCount, months, plexOnHand }: SubscriptionSearch) =>
  [currency, accountCount, months, plexOnHand].includes(undefined)

/** The inputs the URL asks for, as the fields show them. */
export function draftFromSearch(
  search: SubscriptionSearch,
  defaults: PlannerInputs = DEFAULT_PLANNER_INPUTS,
): PlannerDraft {
  return {
    currency: search.currency ?? defaults.currency,
    accountCount: String(search.accountCount ?? defaults.accountCount),
    months: String(search.months ?? defaults.months),
    plexOnHand: String(search.plexOnHand ?? defaults.plexOnHand),
  }
}

/** Every input goes into the URL, so a shared link doesn't depend on the reader's defaults. */
export function searchFromDraft(draft: PlannerDraft): SubscriptionSearch {
  const { currency, accountCount, months, plexOnHand } = fromDraft(draft)
  return {
    currency,
    accountCount: accountCount ?? '',
    months: months ?? '',
    plexOnHand: plexOnHand ?? '',
  }
}
