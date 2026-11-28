# OneGTMLab.SalesCycleLength

.NET library and command line tool (salescyclelength). Give it a CSV of deals with a created date, a closed date and an outcome, and it reports how long deals take to close for each segment: number of deals, average days, median days, 75th percentile (nearest rank) and the longest deal, plus an ALL row. Days are the closed date minus the created date. By default only won deals are counted; use --outcome lost or --outcome all to change that. A deal that closes before it was created, or a bad date, stops the run with an error.

Part of the [OneGTMLab](https://www.onegtmlab.dev) free GTM tools. Background on the idea: [bottom of funnel](https://www.onegtmlab.dev/glossary/bottom-of-funnel).

## Install

```
dotnet tool install --global OneGTMLab.SalesCycleLength
# or as a library: dotnet add package OneGTMLab.SalesCycleLength
```

## Use

CSV columns: deal_id, segment, created, closed, outcome. Dates are yyyy-mm-dd and outcome is won or lost. Library: Cycle.Compute(deals, "won") returns one SegmentStats per segment plus the ALL row. The 75th percentile is nearest rank: the value at position ceil(0.75 x n) of the sorted days.

```
$ dotnet run --project src/OneGTMLab.SalesCycleLength -- sample.csv
segment     deals  avg days  median  p75  longest
Mid-market      3     101.3    94.0  120      120
SMB             3      35.0    30.0   45       45
ALL             6      68.2    67.5   94      120
```

## Test

```
dotnet run --project tests
```

Offline, no network calls, no dependencies beyond the language runtime. MIT licensed.
