import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { CoveredRow, RowSale, SubscriptionPlan, UncoveredRow } from '../api/planner'
import { mockApi, requestBody, type MockResponse } from '../test/mockApi'
import { renderApp } from '../test/renderApp'

const PLAN = 'POST /api/planner/subscription'

const usd = (amount: number) => ({ amount, currency: 'USD' as const })

const year = { slug: 'omega-12-months', name: 'Omega 12 months' }
const month = { slug: 'omega-1-month', name: 'Omega 1 month' }

/** Two accounts, each with a year and two single months. */
const nowRow: CoveredRow = {
  kind: 'now',
  label: 'Now',
  sale: null,
  coverable: true,
  total: usd(391.94),
  costPerAccountMonth: usd(14.0),
  differenceToNow: usd(0),
  accounts: [1, 2].map((accountNumber) => ({
    accountNumber,
    purchases: [
      { product: year, store: 'AccountStore', quantity: 1, price: usd(155.99) },
      { product: month, store: 'AccountStore', quantity: 2, price: usd(19.99) },
    ],
    extraDays: 0,
  })),
}

const twoAccounts: SubscriptionPlan = {
  rows: [nowRow],
  storeChecks: [
    { store: 'AccountStore', checkedAt: '2026-06-14T18:30:00+00:00' },
    { store: 'NewEdenStore', checkedAt: '2026-06-10T05:00:00+00:00' },
  ],
}

/** The plan for the same accounts with these rows. */
const planOf = (...rows: SubscriptionPlan['rows']): SubscriptionPlan => ({ ...twoAccounts, rows })

const listRow: CoveredRow = {
  kind: 'list',
  label: 'List prices',
  sale: null,
  coverable: true,
  total: usd(479.9),
  costPerAccountMonth: usd(20.0),
  differenceToNow: usd(87.96),
  accounts: [1, 2].map((accountNumber) => ({
    accountNumber,
    purchases: [{ product: month, store: 'AccountStore', quantity: 12, price: usd(19.99) }],
    extraDays: 0,
  })),
}

const blackFriday: RowSale = {
  id: '6f1d3c1e-0000-4000-8000-000000000001',
  title: 'Black Friday 2025',
  startsAt: '2025-11-27T11:00:00+00:00',
  endsAt: '2025-12-02T11:00:00+00:00',
  startIsApproximate: false,
  endIsApproximate: false,
}

const blackFridayRow: CoveredRow = {
  kind: 'sale',
  label: 'Black Friday',
  sale: blackFriday,
  coverable: true,
  total: usd(274.94),
  costPerAccountMonth: usd(11.46),
  differenceToNow: usd(-117),
  accounts: [1, 2].map((accountNumber) => ({
    accountNumber,
    purchases: [{ product: year, store: 'AccountStore', quantity: 1, price: usd(137.47) }],
    extraDays: 0,
  })),
}

const threeRows = planOf(nowRow, listRow, blackFridayRow)

/** The row as the API sends it when its prices can't cover the need. */
const uncovered = ({ kind, label, sale }: CoveredRow): UncoveredRow => ({
  kind,
  label,
  sale,
  coverable: false,
  total: null,
  costPerAccountMonth: null,
  differenceToNow: null,
  accounts: [],
})

const comparison = () => screen.findByRole('region', { name: 'Price comparison' })

/** The rows of the comparison, once it shows. */
const comparisonRows = async () => within(await comparison()).getAllByRole('listitem')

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

    await act(async () => answer({ body: planOf({ ...nowRow, total: usd(587.91) }) }))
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
    const accounts = [{ ...nowRow.accounts[0], extraDays: 60 }]
    mockApi({ [PLAN]: { body: planOf({ ...nowRow, accounts }) } })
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
    const [first, second] = nowRow.accounts
    const accounts: CoveredRow['accounts'] = [
      first,
      { ...second, purchases: [{ ...second.purchases[0], store: 'NewEdenStore' }] },
    ]
    mockApi({ [PLAN]: { body: planOf({ ...nowRow, accounts }) } })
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

  it('lists every set of prices with its figures and its difference to now', async () => {
    mockApi({ [PLAN]: { body: threeRows } })
    renderApp('/planner/subscription')

    const [now, list, sale] = await comparisonRows()
    expect(await comparisonRows()).toHaveLength(3)
    expect(within(list).getByRole('heading', { name: 'List prices' })).toBeInTheDocument()
    expect(list).toHaveTextContent('Total$479.90')
    expect(list).toHaveTextContent('Per account-month$20.00')
    expect(list).toHaveTextContent('Difference to now+$87.96')
    expect(within(sale).getByRole('heading', { name: 'Black Friday' })).toBeInTheDocument()
    expect(sale).toHaveTextContent('Total$274.94')
    expect(sale).toHaveTextContent('Difference to now−$117.00')
    // "Now" is what the others are compared with.
    expect(now).not.toHaveTextContent('Difference')
  })

  it('shows a difference that rounds to nothing without a sign', async () => {
    mockApi({ [PLAN]: { body: planOf(nowRow, { ...listRow, differenceToNow: usd(-0.001) }) } })
    renderApp('/planner/subscription')

    const [, list] = await comparisonRows()
    expect(list).toHaveTextContent('Difference to now$0.00')
  })

  it('names the sale behind a sale row, with its dates', async () => {
    mockApi({ [PLAN]: { body: threeRows } })
    renderApp('/planner/subscription')

    const [, , sale] = await comparisonRows()
    expect(sale).toHaveTextContent('Black Friday 2025')
    expect(sale).toHaveTextContent('27 Nov 2025 – 2 Dec 2025 UTC')
  })

  it.each([
    [{ startIsApproximate: true }, '~ 27 Nov 2025 – 2 Dec 2025 UTC'],
    [{ endIsApproximate: true }, '27 Nov 2025 – ~ 2 Dec 2025 UTC'],
    [{ endsAt: null }, 'From 27 Nov 2025 UTC, end not known'],
    // Dates are those in UTC, wherever the reader is.
    [{ startsAt: '2025-11-27T23:30:00+00:00', endsAt: '2025-12-02T00:30:00+00:00' }, '27 Nov 2025 – 2 Dec 2025 UTC'],
  ])('shows what is known of a sale’s dates: %o', async (dates, shown) => {
    mockApi({ [PLAN]: { body: planOf(nowRow, { ...blackFridayRow, sale: { ...blackFriday, ...dates } }) } })
    renderApp('/planner/subscription')

    const [, sale] = await comparisonRows()
    expect(sale).toHaveTextContent(shown)
  })

  it('says which sets of prices cannot cover the need, without figures for them', async () => {
    mockApi({ [PLAN]: { body: planOf(nowRow, uncovered(listRow), uncovered(blackFridayRow)) } })
    renderApp('/planner/subscription')

    const [now, list, sale] = await comparisonRows()
    expect(now).toHaveTextContent('Total$391.94')
    for (const row of [list, sale]) {
      expect(row).toHaveTextContent('These accounts can’t be covered at these prices.')
      expect(row).not.toHaveTextContent('Total')
      expect(row).not.toHaveTextContent('$')
      expect(within(row).queryByRole('button')).not.toBeInTheDocument()
    }
    expect(sale).toHaveTextContent('Black Friday 2025')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('shows the shopping lists of the selected row, starting with now', async () => {
    const fetchMock = mockApi({ [PLAN]: { body: threeRows } })
    renderApp('/planner/subscription')
    const card = within(await comparison())
    const lists = () => screen.getByRole('region', { name: 'Shopping lists' })
    const pressed = () =>
      card.getAllByRole('button').map((button) => [button.textContent, button.getAttribute('aria-pressed')])

    expect(pressed()).toEqual([
      ['Now', 'true'],
      ['List prices', 'false'],
      ['Black Friday', 'false'],
    ])
    expect(lists()).toHaveTextContent('At today’s prices.')
    expect(lists()).toHaveTextContent('$155.99')

    fireEvent.click(card.getByRole('button', { name: 'Black Friday' }))

    expect(pressed()).toEqual([
      ['Now', 'false'],
      ['List prices', 'false'],
      ['Black Friday', 'true'],
    ])
    expect(lists()).toHaveTextContent('At the prices of Black Friday 2025.')
    expect(lists()).toHaveTextContent('$137.47')
    expect(lists()).not.toHaveTextContent('$155.99')

    fireEvent.click(card.getByRole('button', { name: 'List prices' }))

    expect(lists()).toHaveTextContent('At list prices.')
    expect(screen.getByRole('article', { name: 'Account 2' })).toHaveTextContent('12 × Omega 1 month')
    // The plan already holds every row's lists.
    expect(planRequests(fetchMock)).toBe(1)
  })

  it('keeps the selected row for new inputs, and shows now while that row cannot cover the need', async () => {
    const cheaper = { ...blackFridayRow, total: usd(199.5) }
    const plans = [threeRows, planOf(nowRow, listRow, cheaper), planOf(nowRow, listRow, uncovered(cheaper))]
    let requests = 0
    mockApi({ [PLAN]: () => ({ body: plans[requests++] }) })
    renderApp('/planner/subscription')
    const lists = () => screen.getByRole('region', { name: 'Shopping lists' })
    fireEvent.click(await screen.findByRole('button', { name: 'Black Friday' }))

    enter('Number of accounts', '3')
    await waitFor(async () => expect(await comparison()).toHaveTextContent('$199.50'))
    expect(screen.getByRole('button', { name: 'Black Friday' })).toHaveAttribute('aria-pressed', 'true')
    expect(lists()).toHaveTextContent('At the prices of Black Friday 2025.')

    enter('Number of accounts', '4')
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Black Friday' })).not.toBeInTheDocument())
    expect(screen.getByRole('button', { name: 'Now' })).toHaveAttribute('aria-pressed', 'true')
    expect(lists()).toHaveTextContent('At today’s prices.')
  })

  it('says which prices the other rows are at, and never what to do', async () => {
    mockApi({ [PLAN]: { body: threeRows } })
    renderApp('/planner/subscription')

    expect(await comparison()).toHaveTextContent(
      'A sale row uses the prices of the most recent sale of its kind, and the list prices of the day it started.',
    )
    expect(screen.getByRole('main')).not.toHaveTextContent(/buy now|wait|you should|recommend|best/i)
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
