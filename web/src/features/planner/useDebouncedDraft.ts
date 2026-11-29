import { useEffect, useEffectEvent, useState } from 'react'
import { draftKey, type PlannerDraft } from '../../lib/plannerInputs'

export const DEBOUNCE_MS = 300

/**
 * The planner inputs while they are edited. `inForce` are the ones the page is planning with. An edit is
 * committed once typing pauses, or at once with `commitNow`; when the inputs in force change from elsewhere
 * (back, forward, a link, saved settings arriving), they replace what was typed.
 */
export function useDebouncedDraft(inForce: PlannerDraft, commit: (draft: PlannerDraft) => void) {
  const key = draftKey(inForce)
  const [state, setState] = useState(() => ({ draft: inForce, key, committed: key }))

  if (state.key !== key) {
    // Our own commit leaves the draft alone: it may already be ahead of what was committed.
    const draft = state.committed === key ? state.draft : inForce
    setState({ draft, key, committed: key })
  }

  const edited = draftKey(state.draft) !== key
  const commitNow = () => {
    const { draft } = state
    setState((current) => ({ ...current, committed: draftKey(draft) }))
    commit(draft)
  }
  const commitAfterPause = useEffectEvent(commitNow)

  // Each edit restarts the pause.
  useEffect(() => {
    if (!edited) return
    const timer = setTimeout(() => commitAfterPause(), DEBOUNCE_MS)
    return () => clearTimeout(timer)
  }, [state.draft, edited])

  const edit = (draft: PlannerDraft) => setState((current) => ({ ...current, draft }))

  return [state.draft, edit, commitNow] as const
}
