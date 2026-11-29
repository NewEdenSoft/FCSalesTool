import { queryOptions } from '@tanstack/react-query'
import type { PlannerInputs, UncheckedPlannerInputs } from '../lib/plannerInputs'
import { api } from './client'

/**
 * The signed-in user's saved planner inputs (GET /api/me/settings); the built-in defaults if
 * they never saved. Only fetch it when signed in. The key holds the user id so one account's
 * settings are never shown to the next one in the same browser.
 */
export const userSettingsQueryOptions = (userId: string) =>
  queryOptions({
    queryKey: ['settings', userId] as const,
    queryFn: ({ signal }) => api<PlannerInputs>('/api/me/settings', { signal }),
  })

export const settingsApi = {
  /** Replaces the saved settings. Takes unvalidated input; the API answers with what it saved. */
  save: (body: UncheckedPlannerInputs) => api<PlannerInputs>('/api/me/settings', { method: 'PUT', body }),
}
