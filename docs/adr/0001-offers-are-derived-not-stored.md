# Offers are derived, not stored

We store **List prices** and **Sales** (with their **Sale items**) and derive an **Offer** — a **Product** at its current price — when it is asked for. We don't keep a table of offer records with their own start and end dates, even though the design spec (DESIGN.md §5) describes an offer that way. Prediction needs each **Sale** as a separate event with its own dates and history, and the regular price must stay separate from discounts. A table of offers would blur both. DESIGN.md's offer record is what the API returns, not what the database stores.
