import { useEffect, useEffectEvent, useState } from 'react'
import { fromDraft, type PlannerDraft } from '../../lib/plannerInputs'

export const DEBOUNCE_MS = 300

const inputsKey = (draft: PlannerDraft) => JSON.stringify(fromDraft(draft))

/**
 * The planner inputs while they are edited. `inForce` are the ones the page is planning with. An edit is
 * committed once typing pauses; when the inputs in force change from elsewhere (back, forward, a link),
 * they replace what was typed.
 */
export function useDebouncedDraft(inForce: PlannerDraft, commit: (draft: PlannerDraft) => void) {
  const key = inputsKey(inForce)
  const [state, setState] = useState(() => ({ draft: inForce, key, committed: key }))

  if (state.key !== key) {
    // Our own commit leaves the draft alone: it may already be ahead of what was committed.
    const draft = state.committed === key ? state.draft : inForce
    setState({ draft, key, committed: key })
  }

  const edited = inputsKey(state.draft) !== key
  const commitDraft = useEffectEvent(() => {
    const { draft } = state
    setState((current) => ({ ...current, committed: inputsKey(draft) }))
    commit(draft)
  })

  // Each edit restarts the pause.
  useEffect(() => {
    if (!edited) return
    const timer = setTimeout(() => commitDraft(), DEBOUNCE_MS)
    return () => clearTimeout(timer)
  }, [state.draft, edited])

  const edit = (draft: PlannerDraft) => setState((current) => ({ ...current, draft }))

  return [state.draft, edit] as const
}
