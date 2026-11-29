import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { SubscriptionPlan } from '../api/planner'
import { mockApi, requestBody, type MockResponse } from '../test/mockApi'
import { renderApp } from '../test/renderApp'

const PLAN = 'POST /api/planner/subscription'

const usd = (amount: number) => ({ amount, currency: 'USD' as const })

const year = { slug: 'omega-12-months', name: 'Omega 12 months' }
const month = { slug: 'omega-1-month', name: 'Omega 1 month' }

/** Two accounts, each with a year and two single months. */
const twoAccounts: SubscriptionPlan = {
  rows: [
    {
      kind: 'now',
      label: 'Now',
      total: usd(391.94),
      costPerAccountMonth: usd(14.0),
      accounts: [1, 2].map((accountNumber) => ({
        accountNumber,
        purchases: [
          { product: year, store: 'AccountStore', quantity: 1, price: usd(155.99) },
          { product: month, store: 'AccountStore', quantity: 2, price: usd(19.99) },
        ],
        extraDays: 0,
      })),
    },
  ],
  storeChecks: [
    { store: 'AccountStore', checkedAt: '2026-06-14T18:30:00+00:00' },
    { store: 'NewEdenStore', checkedAt: '2026-06-10T05:00:00+00:00' },
  ],
}

const comparison = () => screen.findByRole('region', { name: 'Price comparison' })

function enter(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

const planRequests = (fetchMock: ReturnType<typeof mockApi>) =>
  fetchMock.mock.calls.filter(([url]) => url === '/api/planner/subscription').length

describe('subscription planner page', () => {
  afterEach(() => {
    vi.useRealTimers()
  })

  it('takes its inputs from the search params', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription?currency=EUR&accountCount=3&months=24&plexOnHand=500')

    expect(await screen.findByLabelText('Planner currency')).toHaveValue('EUR')
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(3)
    expect(screen.getByLabelText('Months of Omega per account')).toHaveValue(24)
    expect(screen.getByLabelText('PLEX on hand')).toHaveValue(500)
    await comparison()
    expect(planRequests(fetchMock)).toBe(1)
    expect(requestBody(fetchMock, PLAN)).toEqual({ currency: 'EUR', accountCount: 3, months: 24, plexOnHand: 500 })
  })

  it('uses the default for a search param that is missing or not a value of its input', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription?currency=GBP&accountCount=many&months=6')

    expect(await screen.findByLabelText('Planner currency')).toHaveValue('USD')
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(1)
    expect(screen.getByLabelText('Months of Omega per account')).toHaveValue(6)
    await comparison()
    expect(requestBody(fetchMock, PLAN)).toEqual({ currency: 'USD', accountCount: 1, months: 6, plexOnHand: 0 })
  })

  it('writes edits to the search params and asks for one new plan once typing pauses', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: twoAccounts } })
    const { router } = renderApp('/planner/subscription')
    await comparison()

    enter('Planner currency', 'EUR')
    enter('Number of accounts', '1')
    enter('Number of accounts', '12')
    enter('Months of Omega per account', '3')
    enter('PLEX on hand', '250')

    // What is typed shows at once; the URL and the request wait for a pause.
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(12)
    expect(planRequests(fetchMock)).toBe(1)
    await waitFor(() => expect(planRequests(fetchMock)).toBe(2))
    const edited = { currency: 'EUR', accountCount: 12, months: 3, plexOnHand: 250 }
    expect(requestBody(fetchMock, PLAN, 1)).toEqual(edited)
    expect(router.state.location.search).toEqual(edited)
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(12)
  })

  it('waits about 300 ms after the last edit', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription')
    await comparison()
    vi.useFakeTimers()

    enter('Number of accounts', '2')
    await act(() => vi.advanceTimersByTimeAsync(250))
    enter('Number of accounts', '4')
    await act(() => vi.advanceTimersByTimeAsync(250))
    expect(planRequests(fetchMock)).toBe(1)

    await act(() => vi.advanceTimersByTimeAsync(100))
    expect(planRequests(fetchMock)).toBe(2)
  })

  it('follows the URL when it changes by other means', async () => {
    mockApi({ [PLAN]: { body: twoAccounts } })
    const { router } = renderApp('/planner/subscription?accountCount=2')
    expect(await screen.findByLabelText('Number of accounts')).toHaveValue(2)

    await act(() => router.navigate({ to: '/planner/subscription', search: { accountCount: 7 } }))
    expect(screen.getByLabelText('Number of accounts')).toHaveValue(7)

    act(() => router.history.back())
    await waitFor(() => expect(screen.getByLabelText('Number of accounts')).toHaveValue(2))
  })

  it('keeps the previous plan on screen while the next one loads', async () => {
    let answer: (response: MockResponse) => void = () => {}
    let requests = 0
    mockApi({
      [PLAN]: () =>
        ++requests === 1 ? { body: twoAccounts } : new Promise<MockResponse>((resolve) => (answer = resolve)),
    })
    renderApp('/planner/subscription')
    expect(await comparison()).toHaveTextContent('$391.94')

    enter('Number of accounts', '3')
    expect(await screen.findByText('Updating…')).toBeInTheDocument()
    expect(await comparison()).toHaveTextContent('$391.94')
    expect(screen.getByRole('article', { name: 'Account 1' })).toBeInTheDocument()

    await act(async () => answer({ body: { ...twoAccounts, rows: [{ ...twoAccounts.rows[0], total: usd(587.91) }] } }))
    await waitFor(async () => expect(await comparison()).toHaveTextContent('$587.91'))
    expect(screen.queryByText('Updating…')).not.toBeInTheDocument()
  })

  it('is reachable from the main navigation', async () => {
    mockApi({ [PLAN]: { body: twoAccounts } })
    const { router } = renderApp('/')

    const nav = await screen.findByRole('navigation', { name: 'Main' })
    fireEvent.click(within(nav).getByRole('link', { name: 'Planner' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/planner/subscription'))
    await comparison()
    expect(within(nav).getByRole('link', { name: 'Planner' })).toHaveAttribute('aria-current', 'page')
  })

  it('stays the current page in the navigation while inputs are in the URL', async () => {
    mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription?months=6')

    const nav = await screen.findByRole('navigation', { name: 'Main' })
    expect(within(nav).getByRole('link', { name: 'Planner' })).toHaveAttribute('aria-current', 'page')
  })

  it('says it is working on the first plan', async () => {
    mockApi({ [PLAN]: () => new Promise<MockResponse>(() => {}) })
    renderApp('/planner/subscription')

    expect(await screen.findByText('Working out your plan…')).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Price comparison' })).not.toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('shows what the API rejected next to each input, in place of the plan', async () => {
    let requests = 0
    const fetchMock = mockApi({
      [PLAN]: () =>
        ++requests === 1
          ? { body: twoAccounts }
          : {
              status: 400,
              body: {
                title: 'One or more validation errors occurred.',
                errors: { accountCount: ['Enter a whole number of accounts from 1 to 50.'] },
              },
            },
    })
    renderApp('/planner/subscription')
    await comparison()

    enter('Number of accounts', '0')

    expect(await screen.findByRole('alert')).toHaveTextContent('Check the marked inputs to see a plan.')
    const accounts = screen.getByLabelText('Number of accounts')
    expect(accounts).toHaveAttribute('aria-invalid', 'true')
    expect(accounts).toHaveAccessibleDescription(/Enter a whole number of accounts from 1 to 50\./)
    expect(accounts).toHaveValue(0)
    // A plan for other inputs would be misleading.
    expect(screen.queryByRole('region', { name: 'Price comparison' })).not.toBeInTheDocument()
    expect(screen.queryByRole('article')).not.toBeInTheDocument()
    // Asking again wouldn't change the answer.
    expect(planRequests(fetchMock)).toBe(2)
  })

  it('sends an emptied field as missing and keeps it empty', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: twoAccounts } })
    const { router } = renderApp('/planner/subscription')
    await comparison()

    enter('Months of Omega per account', '')

    await waitFor(() => expect(planRequests(fetchMock)).toBe(2))
    expect(requestBody(fetchMock, PLAN, 1)).toMatchObject({ months: null })
    expect(router.state.location.search).toMatchObject({ months: '' })
    expect(screen.getByLabelText('Months of Omega per account')).toHaveValue(null)
  })

  it('says why the need cannot be covered', async () => {
    const fetchMock = mockApi({
      [PLAN]: {
        status: 422,
        body: {
          title: "These accounts can't be covered at today's prices.",
          detail: 'No Omega subscription has a price in EUR today.',
          code: 'need_not_covered',
        },
      },
    })
    renderApp('/planner/subscription?currency=EUR')

    expect(await screen.findByRole('alert')).toHaveTextContent(
      "These accounts can't be covered at today's prices. No Omega subscription has a price in EUR today.",
    )
    expect(screen.queryByRole('region', { name: 'Price comparison' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Try again' })).not.toBeInTheDocument()
    expect(screen.getByLabelText('Planner currency')).not.toHaveAttribute('aria-invalid')
    expect(planRequests(fetchMock)).toBe(1)
  })

  it('shows the plan again once the inputs can be planned', async () => {
    let requests = 0
    mockApi({
      [PLAN]: () =>
        ++requests === 1
          ? { status: 422, body: { title: "These accounts can't be covered at today's prices." } }
          : { body: twoAccounts },
    })
    renderApp('/planner/subscription?currency=EUR')
    await screen.findByRole('alert')

    enter('Planner currency', 'USD')

    expect(await comparison()).toHaveTextContent('$391.94')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('offers to try again when the plan cannot be loaded', async () => {
    let available = false
    mockApi({ [PLAN]: () => (available ? { body: twoAccounts } : { status: 500 }) })
    renderApp('/planner/subscription')

    expect(await screen.findByRole('alert')).toHaveTextContent("Your plan couldn't be loaded.")

    available = true
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await comparison()).toHaveTextContent('$391.94')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('announces a new result to screen readers', async () => {
    mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription')

    expect((await comparison()).closest('[aria-live="polite"]')).not.toBeNull()
  })

  it('shows the days an account gets beyond what it needs', async () => {
    const [row] = twoAccounts.rows
    const accounts = [{ ...row.accounts[0], extraDays: 60 }]
    mockApi({ [PLAN]: { body: { ...twoAccounts, rows: [{ ...row, accounts }] } } })
    renderApp('/planner/subscription')

    expect(await screen.findByRole('article', { name: 'Account 1' })).toHaveTextContent(
      '60 extra days of Omega beyond what you need.',
    )
  })

  it('says when the store the plan buys from was last checked', async () => {
    mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription')

    const checks = await screen.findByRole('list', { name: 'Store checks' })
    // The plan buys nothing in the New Eden Store, so none of its prices were used.
    expect(within(checks).getAllByRole('listitem')).toHaveLength(1)
    expect(checks).toHaveTextContent('Account store prices last checked 14 Jun 2026, 18:30 UTC')
  })

  it('says that a store the plan buys from has not been checked yet', async () => {
    const storeChecks: SubscriptionPlan['storeChecks'] = [
      { store: 'AccountStore', checkedAt: null },
      { store: 'NewEdenStore', checkedAt: '2026-06-10T05:00:00+00:00' },
    ]
    mockApi({ [PLAN]: { body: { ...twoAccounts, storeChecks } } })
    renderApp('/planner/subscription')

    const checks = await screen.findByRole('list', { name: 'Store checks' })
    expect(within(checks).getByRole('listitem')).toHaveTextContent('Account store prices not checked yet')
    expect(checks).not.toHaveTextContent('last checked')
  })

  it('says when each store was checked for a plan that buys from both', async () => {
    const [row] = twoAccounts.rows
    const [first, second] = row.accounts
    const accounts: SubscriptionPlan['rows'][number]['accounts'] = [
      first,
      { ...second, purchases: [{ ...second.purchases[0], store: 'NewEdenStore' }] },
    ]
    mockApi({ [PLAN]: { body: { ...twoAccounts, rows: [{ ...row, accounts }] } } })
    renderApp('/planner/subscription')

    const checks = await screen.findByRole('list', { name: 'Store checks' })
    const [accountStore, newEdenStore] = within(checks).getAllByRole('listitem')
    expect(accountStore).toHaveTextContent('Account store prices last checked 14 Jun 2026, 18:30 UTC')
    expect(newEdenStore).toHaveTextContent('New Eden Store prices last checked 10 Jun 2026, 05:00 UTC')
  })

  it('plans for the default inputs and shows what covering the accounts costs now', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription')

    expect(await screen.findByRole('heading', { level: 1, name: 'Subscription Planner' })).toBeInTheDocument()
    const row = within(await comparison()).getByRole('listitem')
    expect(within(row).getByRole('heading', { name: 'Now' })).toBeInTheDocument()
    expect(row).toHaveTextContent('Total$391.94')
    expect(row).toHaveTextContent('Per account-month$14.00')
    expect(requestBody(fetchMock, PLAN)).toEqual({ currency: 'USD', accountCount: 1, months: 12, plexOnHand: 0 })
  })

  it('shows a shopping list for every account', async () => {
    mockApi({ [PLAN]: { body: twoAccounts } })
    renderApp('/planner/subscription')

    const first = await screen.findByRole('article', { name: 'Account 1' })
    expect(screen.getByRole('article', { name: 'Account 2' })).toBeInTheDocument()
    expect(screen.getAllByRole('article')).toHaveLength(2)
    const [yearly, monthly] = within(first).getAllByRole('listitem')
    expect(yearly).toHaveTextContent('1 × Omega 12 months')
    expect(yearly).toHaveTextContent('Account store')
    expect(yearly).toHaveTextContent('$155.99')
    expect(monthly).toHaveTextContent('2 × Omega 1 month')
    expect(monthly).toHaveTextContent('$19.99 each')
    expect(first).not.toHaveTextContent('extra')
  })
})
