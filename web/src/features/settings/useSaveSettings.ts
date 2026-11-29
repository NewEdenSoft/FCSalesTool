import { useMutation, useQueryClient } from '@tanstack/react-query'
import { meQueryKey } from '../../api/auth'
import { ApiError } from '../../api/client'
import { settingsApi, userSettingsQueryOptions } from '../../api/settings'
import { fromDraft, type PlannerDraft } from '../../lib/plannerInputs'

/** Saves planner inputs as the signed-in user's settings. */
export function useSaveSettings(userId: string | undefined) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (draft: PlannerDraft) => settingsApi.save(fromDraft(draft)),
    onSuccess: (saved) => {
      if (userId) queryClient.setQueryData(userSettingsQueryOptions(userId).queryKey, saved)
    },
    onError: (error) => {
      // The session expired: record that we're signed out.
      if (error instanceof ApiError && error.status === 401) queryClient.setQueryData(meQueryKey, null)
    },
  })
}
