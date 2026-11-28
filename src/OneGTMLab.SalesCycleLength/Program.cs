using OneGTMLab.SalesCycleLength;

const string Usage = "usage: salescyclelength deals.csv [--outcome won|lost|all]\nCSV columns: deal_id, segment, created, closed, outcome (dates yyyy-mm-dd, outcome won or lost). Days = closed minus created. Default is won deals only; p75 is nearest rank. More: https://www.onegtmlab.dev/glossary/bottom-of-funnel";

if (args.Length == 0 || args[0] is "-h" or "--help")
{
    Console.Error.WriteLine(Usage);
    return 2;
}
string? path = null;
string outcome = "won";
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--outcome")
    {
        if (i + 1 >= args.Length) { Console.Error.WriteLine("error: --outcome needs a value (won, lost or all)"); return 2; }
        outcome = args[++i];
    }
    else if (path is null) path = args[i];
    else { Console.Error.WriteLine(Usage); return 2; }
}
if (path is null) { Console.Error.WriteLine(Usage); return 2; }
try
{
    Console.Write(Cycle.Format(Cycle.Compute(Cycle.ParseCsv(File.ReadAllText(path)), outcome)));
    return 0;
}
catch (Exception e) when (e is ArgumentException or IOException)
{
    Console.Error.WriteLine("error: " + e.Message);
    return 1;
}
