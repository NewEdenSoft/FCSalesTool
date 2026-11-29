# The Subscription Planner compares prices; it doesn't plan subscriptions

The planner answers "what would covering N accounts for M months cost at today's prices, compared with normal prices and recent **Sales**?", not "when should each account renew?". So it has no per-account expiry dates and no bridging subscriptions, and the "now vs sale" comparison is its main result, not a later add-on. It still looks for the cheapest combination across accounts, because PLEX from one pack can pay for Omega on another account.

## Consequences

- PLEX inside a bundle is valued at the PLEX **List price**, not at CCP's stated saving (not every bundle has one) and not at today's cheapest PLEX (that would change with every PLEX sale).
- Unused PLEX is shown as leftover, and its value is not subtracted from the total.
- Contents other than Omega and PLEX (skins, skill points, MCTs, extractors) don't count towards the cost. They are listed as "also included", and the Skillpoint Planner values the skill-point ones.
- Comparisons are stated as facts, never as advice to buy or wait.
