import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { meQueryKey } from '../../api/auth'
import { ApiError, formErrors } from '../../api/client'
import { settingsApi, userSettingsQueryOptions } from '../../api/settings'
import { FormError, StatusPanel } from '../../components/forms'
import { button } from '../../components/ui'
import { fromDraft, toDraft, type PlannerDraft, type PlannerInputs } from '../../lib/plannerInputs'
import { PlannerInputFields } from '../planner/PlannerInputFields'

/** Edits and saves the signed-in user's planner inputs. */
export function SettingsForm({ userId, settings }: { userId: string; settings: PlannerInputs }) {
  const queryClient = useQueryClient()
  // `null` until the user edits, so the form follows what is saved (also when changed elsewhere).
  const [edits, setEdits] = useState<PlannerDraft | null>(null)
  const draft = edits ?? toDraft(settings)

  const save = useMutation({
    mutationFn: (submitted: PlannerDraft) => settingsApi.save(fromDraft(submitted)),
    onSuccess: (updated, submitted) => {
      queryClient.setQueryData(userSettingsQueryOptions(userId).queryKey, updated)
      // Keep what was typed while the request was running.
      setEdits((current) => (current === submitted ? null : current))
    },
    onError: (error) => {
      // The session expired: record that we're signed out, and the page sends us to sign in.
      if (error instanceof ApiError && error.status === 401) queryClient.setQueryData(meQueryKey, null)
    },
  })
  const { fields, form } = formErrors(save.error)

  function change(next: PlannerDraft) {
    setEdits(next)
    // The last result no longer describes what is on screen.
    if (!save.isPending) save.reset()
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    save.mutate(draft)
  }

  return (
    <form onSubmit={submit} className="flex flex-col gap-4" noValidate>
      <PlannerInputFields value={draft} errors={fields} onChange={change} />
      <FormError message={form} />
      <button type="submit" className={`${button.primary} self-start`} disabled={save.isPending}>
        {save.isPending ? 'Saving…' : 'Save settings'}
      </button>
      {save.isSuccess && edits === null && (
        <StatusPanel title="Settings saved">
          <p>These are now your planner defaults on every device you sign in on.</p>
        </StatusPanel>
      )}
    </form>
  )
}
