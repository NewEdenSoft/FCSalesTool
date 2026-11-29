import { useState, type FormEvent } from 'react'
import { formErrors } from '../../api/client'
import { FormError, StatusPanel } from '../../components/forms'
import { button } from '../../components/ui'
import { toDraft, type PlannerDraft, type PlannerInputs } from '../../lib/plannerInputs'
import { PlannerInputFields } from '../planner/PlannerInputFields'
import { useSaveSettings } from './useSaveSettings'

/** Edits and saves the signed-in user's planner inputs. */
export function SettingsForm({ userId, settings }: { userId: string; settings: PlannerInputs }) {
  // `null` until the user edits, so the form follows what is saved (also when changed elsewhere).
  const [edits, setEdits] = useState<PlannerDraft | null>(null)
  const draft = edits ?? toDraft(settings)

  // A 401 signs us out, and the page then sends us to sign in.
  const save = useSaveSettings(userId)
  const { fields, form } = formErrors(save.error)

  function change(next: PlannerDraft) {
    setEdits(next)
    // The last result no longer describes what is on screen.
    if (!save.isPending) save.reset()
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    // Once saved, follow the settings again, but keep what was typed while the request was running.
    save.mutate(draft, { onSuccess: () => setEdits((current) => (current === draft ? null : current)) })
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
