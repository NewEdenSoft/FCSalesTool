import { describe, expect, it, vi } from 'vitest'
import { ApiError } from './client'
import { createQueryClient } from './queryClient'

/** How often a query that keeps failing with `error` is asked for. */
async function attempts(error: Error) {
  const queryFn = vi.fn(() => Promise.reject(error))
  await expect(createQueryClient().fetchQuery({ queryKey: ['failing'], queryFn, retryDelay: 0 })).rejects.toBe(error)
  return queryFn.mock.calls.length
}

describe('query client', () => {
  it('shows what the API refused at once, because asking again gets the same answer', async () => {
    expect(await attempts(new ApiError(400, {}))).toBe(1)
    expect(await attempts(new ApiError(422, {}))).toBe(1)
  })

  it('asks once more after a failure that may pass', async () => {
    expect(await attempts(new ApiError(500, {}))).toBe(2)
    expect(await attempts(new TypeError('Failed to fetch'))).toBe(2)
  })
})
