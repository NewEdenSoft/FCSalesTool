import { ApiError, formErrors } from '../../api/client'
import { draftKey, type PlannerDraft } from '../../lib/plannerInputs'
import { useSaveSettings } from '../settings/useSaveSettings'

/** "Save as my settings" for the inputs on screen: what to show about the last save, and how to save. */
export function useSaveAsSettings(userId: string | undefined, draft: PlannerDraft) {
  const mutation = useSaveSettings(userId)
  // What the API said about particular inputs only holds while they are the ones on screen.
  const current = mutation.variables !== undefined && draftKey(mutation.variables) === draftKey(draft)
  const { fields, form } = formErrors(mutation.error)
  const rejected = current && Object.keys(fields).length > 0
  // The save found that nobody is signed in any more. That stays true however the inputs change.
  const sessionEnded = !userId && mutation.error instanceof ApiError && mutation.error.status === 401

  return {
    saving: mutation.isPending,
    saved: mutation.isSuccess && current,
    fieldErrors: current ? fields : {},
    error: form ?? (rejected ? 'Check the marked inputs to save them.' : undefined),
    sessionEnded,
    save: () => mutation.mutate(draft),
    /** Called on every edit: the last answer is out of date. */
    forget: () => {
      if (!mutation.isPending && !sessionEnded) mutation.reset()
    },
  }
}
