import { keepPreviousData, queryOptions } from '@tanstack/react-query'
import type { Currency } from '../lib/format'
import type { UncheckedPlannerInputs } from '../lib/plannerInputs'
import { api } from './client'

export interface Money {
  /** Unrounded; round only for display. */
  amount: number
  currency: Currency
}

export type Store = 'AccountStore' | 'NewEdenStore'

/** A number of one product, to buy for one account. */
export interface PlanPurchase {
  product: { slug: string; name: string }
  store: Store
  quantity: number
  /** The price of one. */
  price: Money
}

/** One account's shopping list. */
export interface AccountPlan {
  /** Counts from 1. */
  accountNumber: number
  purchases: PlanPurchase[]
  /** Days of Omega the purchases give beyond what is needed. */
  extraDays: number
}

/** The cheapest way to cover the need at one set of prices. */
export interface ComparisonRow {
  kind: 'now'
  label: string
  total: Money
  costPerAccountMonth: Money
  accounts: AccountPlan[]
}

export interface SubscriptionPlan {
  rows: ComparisonRow[]
  /** The latest store check of every store, whether or not the plan buys from it. */
  storeChecks: StoreCheck[]
}

/** When a store's prices were last confirmed. */
export interface StoreCheck {
  store: Store
  /** `null`: never checked. */
  checkedAt: string | null
}

/**
 * The plan for some inputs (POST /api/planner/subscription). The API validates the inputs. The previous
 * plan stays available while the one for new inputs loads.
 */
export const subscriptionPlanQueryOptions = (inputs: UncheckedPlannerInputs) =>
  queryOptions({
    queryKey: ['planner', 'subscription', inputs] as const,
    queryFn: ({ signal }) =>
      api<SubscriptionPlan>('/api/planner/subscription', { method: 'POST', body: inputs, signal }),
    placeholderData: keepPreviousData,
  })
