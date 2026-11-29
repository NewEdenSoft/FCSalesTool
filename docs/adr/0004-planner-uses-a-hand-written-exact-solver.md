# The Subscription Planner uses a hand-written exact solver

Every account in a plan needs the same number of Omega days (PLAN.md §5.1), so the optimisation in PLAN.md §5.3 reduces to two choices: how many accounts use each **coverage pattern** (one account's mix of account-bound offers and NES Omega), and which PLEX-only packs make up any PLEX shortfall. We solve that with a small exact dynamic programme in plain C#, a pure `SubscriptionSolver` in Application. It is deterministic, has no native dependency, and is tested like any other planner code.

We considered Google OR-Tools CP-SAT, which would solve the §5.3 model as written. We rejected it for its native binaries per platform (which tie hosting to supported runtimes), the tuning a fast solve needs, and determinism that holds only with a single worker and a fixed seed. Plain exhaustive search over the raw variables is too large at the input bounds (50 accounts, 36 months).

## Consequences

- PLAN.md §5.3 stays the specification: the solver must return an optimum of that model, including the tie-breaking order and purchase limits as a total cap of `limit × accountCount`.
- Coverage patterns for one account are pruned by dominance on cash cost, net PLEX (used minus produced), number of purchases and number of purchase-limited items. A pruned pattern is never better under the tie-breaking order, so the result stays exact.
- The DP runs over accounts covered, net PLEX balance and uses of purchase-limited offers; a precomputed unbounded knapsack gives the cheapest PLEX-only packs for any shortfall. Budget mode runs the same DP with spend as the constraint and covered account-days as the objective.
- Tests compare the solver with a brute-force solver (test code only) on tiny randomised cases, check hand-written cases from real store snapshots, and assert a solve under 50 ms at the largest inputs.
- **Revisit** if accounts may need different numbers of days, if offers start depending on each other in ways per-account patterns can't express, or if the 50 ms benchmark can't be met.
