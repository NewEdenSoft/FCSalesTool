import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { createFileRoute, Navigate, redirect } from '@tanstack/react-router'
import { meQueryOptions } from '../api/auth'
import { userSettingsQueryOptions } from '../api/settings'
import { LoadError } from '../components/forms'
import { eyebrow, panel } from '../components/ui'
import { SettingsForm } from '../features/settings/SettingsForm'

export const Route = createFileRoute('/settings')({
  beforeLoad: async ({ context, location }) => {
    const me = await context.queryClient.ensureQueryData(meQueryOptions())
    if (!me) throw redirect({ to: '/login', search: { redirect: location.href } })
  },
  component: SettingsPage,
})

/** DESIGN.md §4 template 3 — Sidebar form + supporting panel. */
function SettingsPage() {
  const { data: me } = useSuspenseQuery(meQueryOptions())

  // Signed out elsewhere (or session expired): back to sign-in.
  if (!me) return <Navigate to="/login" search={{ redirect: '/settings' }} />

  return (
    <>
      <header className="flex flex-col gap-3">
        <p className={`${eyebrow} text-ow-plex`}>Account</p>
        <h1 className="text-h1 font-bold">Settings</h1>
      </header>
      <div className="flex flex-wrap items-start gap-8">
        <SettingsPanel key={me.id} userId={me.id} />
        <section aria-labelledby="about-settings-title" className={`${panel.base} min-w-0 flex-[999_1_560px] gap-3`}>
          <h2 id="about-settings-title" className="text-h4">
            About these settings
          </h2>
          <p className="text-ow-muted">
            Planner defaults are saved to your account, so they are the same on every device you sign in on.
          </p>
          <p className="text-body-sm text-ow-muted">
            The currency menu in the header belongs to this browser and doesn’t change them.
          </p>
        </section>
      </div>
    </>
  )
}

function SettingsPanel({ userId }: { userId: string }) {
  const { data: settings, isError, isFetching, refetch } = useQuery(userSettingsQueryOptions(userId))

  return (
    <section aria-labelledby="planner-defaults-title" className={`${panel.base} min-w-0 flex-[1_1_360px] gap-5`}>
      <h2 id="planner-defaults-title" className="text-h3">
        Planner defaults
      </h2>
      {settings ? (
        <SettingsForm userId={userId} settings={settings} />
      ) : isError ? (
        <LoadError message="Your settings couldn't be loaded." retrying={isFetching} onRetry={() => void refetch()} />
      ) : (
        <p className="text-ow-muted">Loading your settings…</p>
      )}
    </section>
  )
}
