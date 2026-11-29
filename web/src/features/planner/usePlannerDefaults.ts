import { useQuery } from '@tanstack/react-query'
import { meQueryOptions } from '../../api/auth'
import { userSettingsQueryOptions } from '../../api/settings'
import { DEFAULT_PLANNER_INPUTS, type PlannerInputs } from '../../lib/plannerInputs'

interface PlannerDefaults {
  /** The signed-in user, if any. */
  userId: string | undefined
  /** Undefined until it is known whose inputs to start from. */
  defaults: PlannerInputs | undefined
  /** Set when saved settings couldn't be loaded, so the built-in defaults stand in. Tries again. */
  retry: (() => void) | undefined
}

/**
 * What a planner starts from: the signed-in user's saved settings, or the built-in defaults for an
 * anonymous visitor and when the settings can't be loaded.
 */
export function usePlannerDefaults(): PlannerDefaults {
  const session = useQuery(meQueryOptions())
  const me = session.data
  const settings = useQuery({ ...userSettingsQueryOptions(me?.id ?? ''), enabled: Boolean(me) })

  // What is still to be found out: whether someone is signed in, then what they saved.
  const source = me ? settings : session
  // Stays true while trying again, so the inputs don't go away in the meantime.
  const failed = source.data === undefined && source.errorUpdateCount > 0

  return {
    userId: me?.id,
    defaults:me === null || failed ? DEFAULT_PLANNER_INPUTS : settings.data,
    retry: failed ? () => void source.refetch() : undefined,
  }
}
