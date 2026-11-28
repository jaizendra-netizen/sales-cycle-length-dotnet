using OneGTMLab.SalesCycleLength;
var fail = 0;
void Check(string name, bool ok) { Console.WriteLine((ok ? "ok   " : "FAIL ") + name); if (!ok) fail++; }
bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;
static bool Throws(Action a) { try { a(); return false; } catch (ArgumentException) { return true; } }

// Hand-checked dates: Jan 5 to Feb 4 = 30 days, Jan 10 to Feb 24 = 21 + 24 = 45, Feb 1 to Mar 3 = 28 + 2 = 30 (2026 is not a leap year),
// Feb 10 to Apr 1 = 18 + 31 + 1 = 50, Jan 15 to Apr 15 = 16 + 28 + 31 + 15 = 90, Feb 1 to May 6 = 28 + 31 + 30 + 5 = 94,
// Mar 1 to Jun 29 = 31 + 30 + 31 + 28 = 120, Mar 10 to May 9 = 21 + 30 + 9 = 60.
var csv = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "sample.csv"));
var deals = Cycle.ParseCsv(csv);
Check("parsed 8 deals", deals.Count == 8);
Check("days D1..D4", deals[0].Days == 30 && deals[1].Days == 45 && deals[2].Days == 30 && deals[3].Days == 50);
Check("days D5..D8", deals[4].Days == 90 && deals[5].Days == 94 && deals[6].Days == 120 && deals[7].Days == 60);

var won = Cycle.Compute(deals);
Check("won: segments sorted then ALL", won.Count == 3 && won[0].Segment == "Mid-market" && won[1].Segment == "SMB" && won[2].Segment == "ALL");
// SMB won = 30, 30, 45: avg 105 / 3 = 35, median 30, p75 rank ceil(2.25) = 3 -> 45, longest 45
Check("SMB won", won[1].Deals == 3 && Near(won[1].AverageDays, 35) && Near(won[1].MedianDays, 30) && won[1].P75Days == 45 && won[1].LongestDays == 45);
// Mid-market won = 90, 94, 120: avg 304 / 3 = 101.333..., median 94, p75 = 120, longest 120
Check("Mid-market won", won[0].Deals == 3 && Near(won[0].AverageDays, 304.0 / 3) && Near(won[0].MedianDays, 94) && won[0].P75Days == 120 && won[0].LongestDays == 120);
// ALL won = 30, 30, 45, 90, 94, 120: avg 409 / 6 = 68.166..., median (45 + 90) / 2 = 67.5, p75 rank ceil(4.5) = 5 -> 94
Check("ALL won", won[2].Deals == 6 && Near(won[2].AverageDays, 409.0 / 6) && Near(won[2].MedianDays, 67.5) && won[2].P75Days == 94 && won[2].LongestDays == 120);

var lost = Cycle.Compute(deals, "lost");
// lost = 50 (SMB) and 60 (Mid-market): ALL average 55, median (50 + 60) / 2 = 55
Check("lost: SMB 50, Mid-market 60, ALL 55", lost[1].Deals == 1 && lost[1].LongestDays == 50 && lost[0].LongestDays == 60 && Near(lost[2].MedianDays, 55) && Near(lost[2].AverageDays, 55));
var all = Cycle.Compute(deals, "all");
// all 8 days sorted: 30, 30, 45, 50, 60, 90, 94, 120: sum 519, avg 64.875, median (50 + 60) / 2 = 55, p75 rank 6 -> 90
Check("all outcomes ALL row", all[2].Deals == 8 && Near(all[2].AverageDays, 64.875) && Near(all[2].MedianDays, 55) && all[2].P75Days == 90);
Check("nearest rank p75 of 4 values", Cycle.Percentile(new[] { 1, 2, 3, 4 }, 75) == 3);
Check("median of even and odd", Near(Cycle.Median(new[] { 1, 2, 3, 4 }), 2.5) && Near(Cycle.Median(new[] { 1, 2, 3 }), 2));
Check("same-day deal is 0 days", Cycle.ParseCsv("deal_id,segment,created,closed,outcome\nX,A,2026-03-01,2026-03-01,won\n")[0].Days == 0);

var text = Cycle.Format(won);
Check("format has ALL row", text.Contains("ALL") && text.Contains("68.2") && text.Contains("101.3"));

const string H = "deal_id,segment,created,closed,outcome\n";
Check("closed before created", Throws(() => Cycle.ParseCsv(H + "X,A,2026-03-02,2026-03-01,won\n")));
Check("bad date", Throws(() => Cycle.ParseCsv(H + "X,A,2026-13-01,2026-03-01,won\n")));
Check("bad date format", Throws(() => Cycle.ParseCsv(H + "X,A,01/03/2026,2026-03-05,won\n")));
Check("bad outcome", Throws(() => Cycle.ParseCsv(H + "X,A,2026-03-01,2026-03-05,open\n")));
Check("missing column", Throws(() => Cycle.ParseCsv("deal_id,segment,created,closed\nX,A,2026-03-01,2026-03-05\n")));
Check("empty input", Throws(() => Cycle.ParseCsv("")));
Check("bad outcome option", Throws(() => Cycle.Compute(deals, "maybe")));
Check("no deals of that outcome", Throws(() => Cycle.Compute(Cycle.ParseCsv(H + "X,A,2026-03-01,2026-03-05,won\n"), "lost")));
return fail;
