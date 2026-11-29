import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Me } from '../api/auth'
import { mockApi, requestBody } from '../test/mockApi'
import { renderApp } from '../test/renderApp'

const me: Me = {
  id: '0190b7c4-0000-7000-8000-000000000001',
  displayName: 'Jita Trader',
  email: 'pilot@example.com',
  emailConfirmed: true,
  hasPassword: true,
  avatarCharacterId: null,
  characters: [],
}

const saved = { currency: 'EUR', accountCount: 3, months: 24, plexOnHand: 1200 }

/** Renders the settings page for a signed-in user and waits for the form. */
async function openSettings(handlers: Parameters<typeof mockApi>[0] = {}) {
  const fetchMock = mockApi({ 'GET /api/me': { body: me }, 'GET /api/me/settings': { body: saved }, ...handlers })
  const app = renderApp('/settings')
  await screen.findByLabelText('Planner currency')
  return { ...app, fetchMock }
}

function enter(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

const save = () => fireEvent.click(screen.getByRole('button', { name: 'Save settings' }))

describe('settings page', () => {
  it('sends signed-out visitors to sign in and brings them back afterwards', async () => {
    const fetchMock = mockApi()
    const { router } = renderApp('/settings')

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'))
    expect(router.state.location.search).toEqual({ redirect: '/settings' })
    expect(fetchMock.mock.calls.map(([url]) => url)).not.toContain('/api/me/settings')
  })

  it('is reachable from the main navigation when signed in', async () => {
    mockApi({ 'GET /api/me': { body: me }, 'GET /api/me/settings': { body: saved } })
    const { router } = renderApp('/')

    const nav = await screen.findByRole('navigation', { name: 'Main' })
    fireEvent.click(await within(nav).findByRole('link', { name: 'Settings' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/settings'))
    expect(await screen.findByLabelText('Number of accounts')).toHaveValue(3)
    expect(within(nav).getByRole('link', { name: 'Settings' })).toHaveAttribute('aria-current', 'page')
  })

  it('has no navigation link when signed out', async () => {
    renderApp('/')

    // The sign-in link shows once the session is known to be signed out.
    await screen.findByRole('link', { name: 'Sign in' })
    expect(screen.queryByRole('link', { name: 'Settings' })).not.toBeInTheDocument()
  })

  it('offers to try again when the settings cannot be loaded', async () => {
    let available = false
    mockApi({
      'GET /api/me': { body: me },
      'GET /api/me/settings': () => (available ? { body: saved } : { status: 500 }),
    })
    renderApp('/settings')

    expect(await screen.findByRole('alert')).toHaveTextContent("Your settings couldn't be loaded.")
    expect(screen.queryByRole('button', { name: 'Save settings' })).not.toBeInTheDocument()

    available = true
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByLabelText('Number of accounts')).toHaveValue(3)
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('goes to sign in when the session has expired', async () => {
    const { router } = await openSettings({ 'PUT /api/me/settings': { status: 401 } })

    save()

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'))
    expect(router.state.location.search).toEqual({ redirect: '/settings' })
  })

  it('saves the edited settings and confirms it', async () => {
    const edited = { currency: 'USD', accountCount: 5, months: 12, plexOnHand: 0 }
    const { fetchMock } = await openSettings({ 'PUT /api/me/settings': { body: edited } })
    expect(screen.queryByRole('status')).not.toBeInTheDocument()

    enter('Planner currency', 'USD')
    enter('Number of accounts', '5')
    enter('Months of Omega per account', '12')
    enter('PLEX on hand', '0')
    save()

    expect(await screen.findByRole('status')).toHaveTextContent('Settings saved')
    expect(requestBody(fetchMock, 'PUT /api/me/settings')).toEqual(edited)
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(5)
  })

  it('shows what the API rejected next to each field and keeps what was typed', async () => {
    const { fetchMock } = await openSettings({
      'PUT /api/me/settings': {
        status: 400,
        body: {
          title: 'One or more validation errors occurred.',
          errors: {
            accountCount: ['Enter a whole number of accounts from 1 to 50.'],
            months: ['Enter a whole number of months from 1 to 36.'],
          },
        },
      },
    })

    enter('Number of accounts', '51')
    enter('Months of Omega per account', '')
    save()

    const accounts = screen.getByLabelText('Number of accounts')
    await waitFor(() => expect(accounts).toHaveAttribute('aria-invalid', 'true'))
    expect(accounts).toHaveAccessibleDescription(/Enter a whole number of accounts from 1 to 50\./)
    expect(accounts).toHaveValue(51)
    expect(screen.getByLabelText('Months of Omega per account')).toHaveAccessibleDescription(
      /Enter a whole number of months from 1 to 36\./,
    )
    expect(screen.getByLabelText('PLEX on hand')).not.toHaveAttribute('aria-invalid')
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    // An empty field is sent as missing, never as 0.
    expect(requestBody(fetchMock, 'PUT /api/me/settings')).toMatchObject({ accountCount: 51, months: null })
  })

  it('drops the confirmation once something is edited again', async () => {
    await openSettings({ 'PUT /api/me/settings': { body: saved } })
    save()
    await screen.findByRole('status')

    enter('Number of accounts', '4')

    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })

  it('says why saving failed when it is not about one field', async () => {
    await openSettings({ 'PUT /api/me/settings': { status: 500, body: { title: 'Something broke on our side.' } } })

    enter('Number of accounts', '4')
    save()

    expect(await screen.findByRole('alert')).toHaveTextContent('Something broke on our side.')
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(4)
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })


  it('shows the saved settings', async () => {
    mockApi({ 'GET /api/me': { body: me }, 'GET /api/me/settings': { body: saved } })
    renderApp('/settings')

    expect(await screen.findByRole('heading', { level: 1, name: 'Settings' })).toBeInTheDocument()
    expect(await screen.findByLabelText('Planner currency')).toHaveValue('EUR')
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(3)
    expect(screen.getByLabelText('Months of Omega per account')).toHaveValue(24)
    expect(screen.getByLabelText('PLEX on hand')).toHaveValue(1200)
  })
})
