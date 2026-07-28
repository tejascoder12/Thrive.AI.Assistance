using System.Globalization;
using System.Text;
using System.Text.Json;
using Npgsql;

// Usage:  dotnet run --project tools/FoodImport -- "C:\path\to\foods.csv"
// CSV header: name,calories,protein,carbs,fat,fiber,servingSize,category,isJunk
// Connection string is read from AIAssistant.API/appsettings.json (no secrets here).

var csvPath = args.Length > 0
    ? args[0]
    : @"C:\Users\tejas\Downloads\indian_food_mapped_updated.csv";

if (!File.Exists(csvPath)) { Console.WriteLine($"CSV not found: {csvPath}"); return; }

var settingsPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
    "AIAssistant.API", "appsettings.json");
settingsPath = Path.GetFullPath(settingsPath);
if (!File.Exists(settingsPath)) { Console.WriteLine($"appsettings.json not found at {settingsPath}"); return; }

using var doc = JsonDocument.Parse(File.ReadAllText(settingsPath));
var conn = doc.RootElement.GetProperty("ConnectionStrings").GetProperty("HostedConnectionString").GetString()!;

static List<string> ParseLine(string line)
{
    var fields = new List<string>();
    var sb = new StringBuilder();
    bool inQuotes = false;
    for (int i = 0; i < line.Length; i++)
    {
        var ch = line[i];
        if (ch == '"')
        {
            if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
            else inQuotes = !inQuotes;
        }
        else if (ch == ',' && !inQuotes) { fields.Add(sb.ToString()); sb.Clear(); }
        else sb.Append(ch);
    }
    fields.Add(sb.ToString());
    return fields;
}

var lines = File.ReadAllLines(csvPath);
if (lines.Length < 2) { Console.WriteLine("empty csv"); return; }

var header = ParseLine(lines[0]).Select(h => h.Trim().ToLowerInvariant()).ToList();
int Ix(string n) => header.IndexOf(n);
int iName = Ix("name"), iCal = Ix("calories"), iPro = Ix("protein"), iCarb = Ix("carbs"),
    iFat = Ix("fat"), iFib = Ix("fiber"), iServ = Ix("servingsize"), iCat = Ix("category"), iJunk = Ix("isjunk");

await using var cn = new NpgsqlConnection(conn);
await cn.OpenAsync();

const string sql = @"
INSERT INTO ""FoodItems"" (""Name"",""DisplayName"",""Calories"",""Protein"",""Carbs"",""Fat"",""Fiber"",""ServingSize"",""IsJunk"",""Category"",""IsSystem"",""CreatedAt"",""UpdatedAt"")
VALUES (@n,@d,@cal,@p,@c,@f,@fib,@s,@j,@cat,false,now(),now())
ON CONFLICT (""Name"") DO UPDATE SET
 ""Calories""=EXCLUDED.""Calories"",""Protein""=EXCLUDED.""Protein"",""Carbs""=EXCLUDED.""Carbs"",""Fat""=EXCLUDED.""Fat"",
 ""Fiber""=EXCLUDED.""Fiber"",""ServingSize""=EXCLUDED.""ServingSize"",""Category""=EXCLUDED.""Category"",""UpdatedAt""=now();";

double D(string? s) => double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0;

int ins = 0, skip = 0;
await using var tx = await cn.BeginTransactionAsync();
for (int r = 1; r < lines.Length; r++)
{
    if (string.IsNullOrWhiteSpace(lines[r])) continue;
    var f = ParseLine(lines[r]);
    if (f.Count <= iName) { skip++; continue; }
    var name = f[iName].Trim();
    if (string.IsNullOrWhiteSpace(name)) { skip++; continue; }

    await using var cmd = new NpgsqlCommand(sql, cn, tx);
    cmd.Parameters.AddWithValue("n", name.ToLowerInvariant());
    cmd.Parameters.AddWithValue("d", name);
    cmd.Parameters.AddWithValue("cal", (int)Math.Round(D(f[iCal])));
    cmd.Parameters.AddWithValue("p", D(f[iPro]));
    cmd.Parameters.AddWithValue("c", D(f[iCarb]));
    cmd.Parameters.AddWithValue("f", D(f[iFat]));
    cmd.Parameters.AddWithValue("fib", D(f[iFib]));
    cmd.Parameters.AddWithValue("s", iServ >= 0 && iServ < f.Count ? f[iServ].Trim() : "1 serving");
    cmd.Parameters.AddWithValue("j", iJunk >= 0 && iJunk < f.Count && f[iJunk].Trim().Equals("true", StringComparison.OrdinalIgnoreCase));
    cmd.Parameters.AddWithValue("cat", iCat >= 0 && iCat < f.Count ? (object)f[iCat].Trim().ToLowerInvariant() : DBNull.Value);
    await cmd.ExecuteNonQueryAsync();
    ins++;
}
await tx.CommitAsync();

await using var count = new NpgsqlCommand(@"SELECT COUNT(*) FROM ""FoodItems""", cn);
Console.WriteLine($"Upserted: {ins}, Skipped: {skip}");
Console.WriteLine($"Total FoodItems now: {await count.ExecuteScalarAsync()}");
