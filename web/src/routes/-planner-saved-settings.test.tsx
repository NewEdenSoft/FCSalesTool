import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Me } from '../api/auth'
import type { SubscriptionPlan } from '../api/planner'
import { mockApi, requestBody, type MockResponse } from '../test/mockApi'
import { renderApp } from '../test/renderApp'

const PLAN = 'POST /api/planner/subscription'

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

const plan: SubscriptionPlan = {
  rows: [
    {
      kind: 'now',
      label: 'Now',
      sale: null,
      coverable: true,
      total: { amount: 391.94, currency: 'USD' },
      costPerAccountMonth: { amount: 14, currency: 'USD' },
      differenceToNow: { amount: 0, currency: 'USD' },
      accounts: [{ accountNumber: 1, purchases: [], extraDays: 0 }],
    },
  ],
  storeChecks: [],
}

/** The API as a signed-in user with saved settings sees it. */
const signedIn = (handlers: Parameters<typeof mockApi>[0] = {}) =>
  mockApi({
    'GET /api/me': { body: me },
    'GET /api/me/settings': { body: saved },
    [PLAN]: { body: plan },
    ...handlers,
  })

const comparison = () => screen.findByRole('region', { name: 'Price comparison' })

/** A request that is still running when the test ends. */
const never = () => new Promise<MockResponse>(() => {})

const requests = (fetchMock: ReturnType<typeof mockApi>, path: string) =>
  fetchMock.mock.calls.filter(([url]) => url === path).length

function expectInputs(inputs: typeof saved) {
  expect(screen.getByLabelText('Planner currency')).toHaveValue(inputs.currency)
  expect(screen.getByLabelText('Number of accounts')).toHaveValue(inputs.accountCount)
  expect(screen.getByLabelText('Months of Omega per account')).toHaveValue(inputs.months)
  expect(screen.getByLabelText('PLEX on hand')).toHaveValue(inputs.plexOnHand)
}

describe('subscription planner with saved settings', () => {
  it('starts from the signed-in user’s saved settings and plans only for them', async () => {
    const fetchMock = signedIn()
    renderApp('/planner/subscription')

    await comparison()
    expectInputs(saved)
    expect(requests(fetchMock, '/api/planner/subscription')).toBe(1)
    expect(requestBody(fetchMock, PLAN)).toEqual(saved)
  })

  it('lets the search params override the settings, input by input', async () => {
    const fetchMock = signedIn()
    renderApp('/planner/subscription?currency=USD&months=6')

    await comparison()
    const inputs = { currency: 'USD', accountCount: 3, months: 6, plexOnHand: 1200 }
    expectInputs(inputs)
    expect(requestBody(fetchMock, PLAN)).toEqual(inputs)
  })

  it('doesn’t ask for settings for an anonymous visitor', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: plan } })
    renderApp('/planner/subscription')

    await comparison()
    expectInputs({ currency: 'USD', accountCount: 1, months: 12, plexOnHand: 0 })
    expect(requests(fetchMock, '/api/me/settings')).toBe(0)
  })

  it('holds the inputs and the plan until the settings arrive', async () => {
    let answer: (response: MockResponse) => void = () => {}
    const fetchMock = signedIn({
      'GET /api/me/settings': () => new Promise<MockResponse>((resolve) => (answer = resolve)),
    })
    renderApp('/planner/subscription?months=6')

    expect(await screen.findByText('Loading your inputs…')).toBeInTheDocument()
    await waitFor(() => expect(requests(fetchMock, '/api/me/settings')).toBe(1))
    // Fields shown now would change under the player's hands.
    expect(screen.queryByLabelText('Number of accounts')).not.toBeInTheDocument()
    expect(screen.getByText('Working out your plan…')).toBeInTheDocument()
    expect(requests(fetchMock, '/api/planner/subscription')).toBe(0)

    await act(async () => answer({ body: saved }))

    await comparison()
    expectInputs({ ...saved, months: 6 })
    expect(screen.queryByText('Loading your inputs…')).not.toBeInTheDocument()
    expect(requests(fetchMock, '/api/planner/subscription')).toBe(1)
  })

  it('plans a link that gives every input without waiting for the settings', async () => {
    const fetchMock = signedIn({ 'GET /api/me/settings': never })
    renderApp('/planner/subscription?currency=USD&accountCount=2&months=6&plexOnHand=0')

    await comparison()
    const inputs = { currency: 'USD', accountCount: 2, months: 6, plexOnHand: 0 }
    expectInputs(inputs)
    expect(requestBody(fetchMock, PLAN)).toEqual(inputs)
  })

  it('plans with the defaults when the settings can’t be loaded, and offers to try again', async () => {
    let available = false
    signedIn({ 'GET /api/me/settings': () => (available ? { body: saved } : { status: 500 }) })
    renderApp('/planner/subscription?months=6')

    await comparison()
    expectInputs({ currency: 'USD', accountCount: 1, months: 6, plexOnHand: 0 })
    expect(screen.getByRole('alert')).toHaveTextContent(
      "Your settings couldn't be loaded, so the defaults are used.",
    )

    available = true
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    await waitFor(() => expectInputs({ ...saved, months: 6 }))
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('does the same when it can’t tell whether anyone is signed in', async () => {
    let available = false
    signedIn({ 'GET /api/me': () => (available ? { body: me } : { status: 500 }) })
    renderApp('/planner/subscription')

    await comparison()
    expectInputs({ currency: 'USD', accountCount: 1, months: 12, plexOnHand: 0 })
    expect(screen.getByRole('alert')).toHaveTextContent("Your settings couldn't be loaded")

    available = true
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    await waitFor(() => expectInputs(saved))
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('says nothing about settings a link doesn’t need', async () => {
    signedIn({ 'GET /api/me/settings': { status: 500 } })
    const { queryClient } = renderApp('/planner/subscription?currency=USD&accountCount=2&months=6&plexOnHand=0')

    await comparison()
    await waitFor(() => expect(queryClient.isFetching()).toBe(0))
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })
})

const SAVE = 'PUT /api/me/settings'

const inputsPanel = () => within(screen.getByRole('region', { name: 'Your accounts' }))

function enter(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

const saveButton = () => screen.findByRole('button', { name: 'Save as my settings' })

const save = async () => fireEvent.click(await saveButton())

const saves = (fetchMock: ReturnType<typeof mockApi>) =>
  fetchMock.mock.calls.filter(([, init]) => init?.method === 'PUT').length

/** Renders the planner for a signed-in user and waits for the first plan. */
async function openPlanner(handlers: Parameters<typeof mockApi>[0] = {}, path = '/planner/subscription') {
  const fetchMock = signedIn(handlers)
  const app = renderApp(path)
  await comparison()
  return { ...app, fetchMock }
}

const edited = { currency: 'USD', accountCount: 5, months: 6, plexOnHand: 50 }

function editAll() {
  enter('Planner currency', edited.currency)
  enter('Number of accounts', String(edited.accountCount))
  enter('Months of Omega per account', String(edited.months))
  enter('PLEX on hand', String(edited.plexOnHand))
}

describe('saving the planner inputs', () => {
  it('doesn’t save anything while the inputs are edited', async () => {
    const { fetchMock } = await openPlanner()

    editAll()

    await waitFor(() => expect(requests(fetchMock, '/api/planner/subscription')).toBe(2))
    expect(saves(fetchMock)).toBe(0)
  })

  it('saves the current inputs on request and confirms it', async () => {
    const { fetchMock } = await openPlanner({ [SAVE]: { body: edited } })
    editAll()
    await waitFor(() => expect(requests(fetchMock, '/api/planner/subscription')).toBe(2))
    expect(screen.queryByRole('status')).not.toBeInTheDocument()

    await save()

    expect(await screen.findByRole('status')).toHaveTextContent('Settings saved')
    expect(requestBody(fetchMock, SAVE)).toEqual(edited)
    expect(saves(fetchMock)).toBe(1)
    expectInputs(edited)
  })

  it('saves what is on screen even before the plan has caught up, and keeps it in the URL', async () => {
    const onScreen = { ...saved, accountCount: 4 }
    const { fetchMock, router } = await openPlanner({ [SAVE]: { body: onScreen } })

    enter('Number of accounts', '4')
    await save()

    expect(await screen.findByRole('status')).toHaveTextContent('Settings saved')
    expect(requestBody(fetchMock, SAVE)).toEqual(onScreen)
    await waitFor(() => expect(router.state.location.search).toEqual(onScreen))
    await waitFor(() => expect(requestBody(fetchMock, PLAN, 1)).toEqual(onScreen))
    expectInputs(onScreen)
    expect(screen.getByRole('status')).toBeInTheDocument()
  })

  it('starts the next visit from what was saved', async () => {
    const { router } = await openPlanner({ [SAVE]: { body: edited } })
    editAll()
    await save()
    await screen.findByRole('status')

    // The navigation link carries no inputs.
    fireEvent.click(within(screen.getByRole('navigation', { name: 'Main' })).getByRole('link', { name: 'Planner' }))

    await waitFor(() => expect(router.state.location.search).toEqual({}))
    expectInputs(edited)
  })

  it('saves once while a save is running, and confirms nothing that was edited meanwhile', async () => {
    let answer: (response: MockResponse) => void = () => {}
    const { fetchMock, queryClient } = await openPlanner({
      [SAVE]: () => new Promise<MockResponse>((resolve) => (answer = resolve)),
    })

    await save()
    const button = await screen.findByRole('button', { name: 'Saving…' })
    expect(button).toBeDisabled()
    fireEvent.click(button)
    enter('Number of accounts', '4')
    await act(async () => answer({ body: saved }))

    await waitFor(() => expect(queryClient.isMutating()).toBe(0))
    expect(saves(fetchMock)).toBe(1)
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(4)
    await saveButton()
  })

  it('drops the confirmation once something is edited again', async () => {
    await openPlanner({ [SAVE]: { body: saved } })
    await save()
    await screen.findByRole('status')

    enter('Number of accounts', '4')

    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    // Not even when the edit is undone: the confirmation was for the save before it.
    enter('Number of accounts', '3')
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })

  it('drops the confirmation when the inputs change with the URL', async () => {
    const { router } = await openPlanner({ [SAVE]: { body: saved } })
    await save()
    await screen.findByRole('status')

    await act(() => router.navigate({ to: '/planner/subscription', search: { accountCount: 7 } }))

    await waitFor(() => expect(screen.getByLabelText('Number of accounts')).toHaveValue(7))
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })

  it('shows what the API rejected next to each input and keeps what was typed', async () => {
    await openPlanner({
      [SAVE]: {
        status: 400,
        body: {
          title: 'One or more validation errors occurred.',
          errors: { accountCount: ['Enter a whole number of accounts from 1 to 50.'] },
        },
      },
    })

    enter('Number of accounts', '51')
    await save()

    expect(await inputsPanel().findByRole('alert')).toHaveTextContent('Check the marked inputs to save them.')
    const accounts = screen.getByLabelText('Number of accounts')
    expect(accounts).toHaveAttribute('aria-invalid', 'true')
    expect(accounts).toHaveAccessibleDescription(/Enter a whole number of accounts from 1 to 50\./)
    expect(accounts).toHaveValue(51)
    expect(screen.queryByRole('status')).not.toBeInTheDocument()

    // The next edit makes the answer out of date.
    enter('Number of accounts', '5')
    expect(accounts).not.toHaveAttribute('aria-invalid')
    expect(inputsPanel().queryByRole('alert')).not.toBeInTheDocument()
  })

  it('says why saving failed when it is not about one input, and lets it be tried again', async () => {
    let available = false
    await openPlanner({
      [SAVE]: () =>
        available ? { body: saved } : { status: 500, body: { title: 'Something broke on our side.' } },
    })

    await save()

    expect(await inputsPanel().findByRole('alert')).toHaveTextContent('Something broke on our side.')
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    expectInputs(saved)

    available = true
    await save()

    expect(await screen.findByRole('status')).toHaveTextContent('Settings saved')
    expect(inputsPanel().queryByRole('alert')).not.toBeInTheDocument()
  })

  it('says the session has ended, and leads back to the same inputs after signing in', async () => {
    const onScreen = { ...saved, accountCount: 4 }
    const { router } = await openPlanner({ [SAVE]: { status: 401 } })

    enter('Number of accounts', '4')
    await save()

    expect(await inputsPanel().findByRole('alert')).toHaveTextContent('Your session has ended, so nothing was saved.')
    // The header knows too, and there is nobody to save for.
    expect(screen.getByRole('link', { name: 'Sign in' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save as my settings' })).not.toBeInTheDocument()
    // Not the anonymous defaults: what was on screen stays.
    await waitFor(() => expect(router.state.location.search).toEqual(onScreen))
    expectInputs(onScreen)

    // Still the way back after further edits.
    enter('Number of accounts', '5')
    await waitFor(() => expect(router.state.location.search).toMatchObject({ accountCount: 5 }))
    fireEvent.click(inputsPanel().getByRole('link', { name: 'Sign in again' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'))
    const { redirect } = router.state.location.search as { redirect: string }
    expect(redirect).toMatch(/^\/planner\/subscription\?.*accountCount=5/)
  })

  it('isn’t offered to an anonymous visitor', async () => {
    mockApi({ [PLAN]: { body: plan } })
    renderApp('/planner/subscription')

    await comparison()
    // The sign-in link shows once the session is known to be signed out.
    await screen.findByRole('link', { name: 'Sign in' })
    expect(screen.queryByRole('button', { name: 'Save as my settings' })).not.toBeInTheDocument()
  })
})
