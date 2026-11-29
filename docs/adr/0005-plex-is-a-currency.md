# PLEX is a currency

A **New Eden Store** price is `Money` whose `Currency` is `PLEX`, so one `ListPrice` table and one `SaleItem` table serve both stores, and **Offers**, **Unit costs** and **Price history** have one shape. A **Product**'s **Store** fixes which currencies its prices may use: EUR or USD in the **Account store**, PLEX in the New Eden Store. Users only ever choose EUR or USD.

We considered a separate PLEX amount type. The compiler would then keep PLEX and real money apart, but every price entity, query and offer would need a second form.

## Consequences

- Mixing PLEX with real money throws at run time, as mixing EUR with USD does. Turning PLEX into real money is an explicit step through a PLEX **Unit cost**.
- Code that takes a currency from a user must reject `PLEX`: accept it only if `Store.AccountStore.SellsIn(currency)`.
- A PLEX price is a whole number of PLEX. Figures derived from it, such as unit costs, are not rounded.
