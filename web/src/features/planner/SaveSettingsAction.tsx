import { Link, useLocation } from '@tanstack/react-router'
import { FormError, StatusPanel } from '../../components/forms'
import { button } from '../../components/ui'

interface SaveSettingsActionProps {
  saving: boolean
  /** The inputs on screen are the ones just saved. */
  saved: boolean
  /** Why the last save failed. */
  error?: string
  /** The save was refused because the session had ended: signing in comes before saving again. */
  sessionEnded: boolean
  onSave: () => void
}

/** The signed-in user's way to make the planner's inputs their defaults; editing alone never does. */
export function SaveSettingsAction({ saving, saved, error, sessionEnded, onSave }: SaveSettingsActionProps) {
  const location = useLocation()

  if (sessionEnded) {
    return (
      <p role="alert" className="text-body-sm text-ow-danger">
        Your session has ended, so nothing was saved.{' '}
        <Link to="/login" search={{ redirect: location.href }}>
          Sign in again
        </Link>
      </p>
    )
  }

  return (
    <div className="flex flex-col gap-4">
      <FormError message={error} />
      <button type="button" className={`${button.secondary} self-start`} onClick={onSave} disabled={saving}>
        {saving ? 'Saving…' : 'Save as my settings'}
      </button>
      {saved && (
        <StatusPanel title="Settings saved">
          <p>The planner now starts from these inputs on every device you sign in on.</p>
        </StatusPanel>
      )}
    </div>
  )
}
