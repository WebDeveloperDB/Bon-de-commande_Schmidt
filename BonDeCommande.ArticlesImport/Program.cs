using System.Globalization;
using System.Text.Json;
using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

internal static class Program
{
    private const string DefaultSheetName = "BaseArticle";
    private const string DefaultSiteCode = "CEN";
    private const string DefaultConnectionString =
        "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=DB_BonDeCommande;Integrated Security=True;TrustServerCertificate=True";

    private static int Main(string[] args)
    {
        var options = ImportOptions.Parse(args);
        if (options.ShowHelp)
        {
            PrintHelp();
            return 1;
        }

        var repoRoot = FindRepoRoot();
        var excelPath = ResolveExcelPath(repoRoot, options.ExcelPath);
        if (excelPath == null)
        {
            Console.Error.WriteLine("Excel file not found. Use --excel <path>.");
            return 1;
        }

        var sheetName = options.SheetName ?? DefaultSheetName;
        var connectionString = ResolveConnectionString(repoRoot, options.ConnectionString, options.ConfigPath, options.SiteCode);

        using var context = new MESDbContext(connectionString);
        if (!context.Database.CanConnect())
        {
            Console.Error.WriteLine("Database connection failed. Check the connection string.");
            return 1;
        }

        var result = ImportArticles(context, excelPath, sheetName, options.BatchSize, options.ReplaceData, options.MaxRows);
        Console.WriteLine($"Imported {result.Imported} rows, skipped {result.Skipped} rows.");
        return 0;
    }

    private static ImportResult ImportArticles(
        MESDbContext context,
        string excelPath,
        string sheetName,
        int batchSize,
        bool replaceData,
        int? maxRows)
    {
        using var workbook = new XLWorkbook(excelPath);
        var worksheet = workbook.Worksheets.FirstOrDefault(s => s.Name.Equals(sheetName, StringComparison.OrdinalIgnoreCase));
        if (worksheet == null)
        {
            throw new InvalidOperationException($"Sheet '{sheetName}' not found.");
        }

        if (replaceData)
        {
            context.Database.ExecuteSqlRaw("DELETE FROM [dbo].[ArticleWorkPostAuthorizations]");
            context.Database.ExecuteSqlRaw("DELETE FROM [dbo].[OrderLines]");
            context.Database.ExecuteSqlRaw("DELETE FROM [dbo].[Articles]");
            context.Database.ExecuteSqlRaw("DBCC CHECKIDENT ('[dbo].[Articles]', RESEED, 0)");
        }

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        var now = DateTime.UtcNow;
        var imported = 0;
        var skipped = 0;
        var batch = new List<Article>(batchSize);
        var processed = 0;

        context.ChangeTracker.AutoDetectChangesEnabled = false;

        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            var row = worksheet.Row(rowNumber);
            if (row.IsEmpty())
            {
                continue;
            }

            if (maxRows.HasValue && processed >= maxRows.Value)
            {
                break;
            }

            processed++;

            var reference = Truncate(GetCellString(row, 1), 50);
            if (string.IsNullOrWhiteSpace(reference))
            {
                skipped++;
                continue;
            }

            var designation = Truncate(GetCellString(row, 2), 200) ?? string.Empty;

            var article = new Article
            {
                Reference = reference,
                Designation = designation,
                Famille = Truncate(GetCellString(row, 3), 50),
                Quantite = GetCellString(row, 4),
                Pdc = GetCellString(row, 5),
                DepotPourU2 = GetCellString(row, 6),
                UnitePourU2 = GetCellString(row, 7),
                DepotPourLvr = GetCellString(row, 8),
                UnitePourLvr = GetCellString(row, 9),
                DepotPourU1 = GetCellString(row, 10),
                UnitePourU1 = GetCellString(row, 11),
                DepotPourU3 = GetCellString(row, 12),
                UnitePourU3 = GetCellString(row, 13),
                DepotPourCls = GetCellString(row, 14),
                UnitePourCls = GetCellString(row, 15),
                DepotOrigine = GetCellString(row, 16),
                UniteDepotOrigine = GetCellString(row, 17),
                LieuStockageU2 = GetCellString(row, 18),
                LieuStockageLvr = GetCellString(row, 19),
                LieuStockageLvrQuinc = GetCellString(row, 20),
                LieuStockageU1 = GetCellString(row, 21),
                LieuStockageU3 = GetCellString(row, 22),
                LieuStockageCls = GetCellString(row, 23),
                LieuStockageDepotOrigine = GetCellString(row, 24),
                StatutArticle1 = GetCellString(row, 25),
                DebutValidite1 = GetCellString(row, 26),
                StartDate = GetCellDate(row, 27),
                EndDate = GetCellDate(row, 28),
                Commentaires = GetCellString(row, 29),
                Unit = Truncate(GetCellString(row, 30), 50),
                ColVide1 = GetCellString(row, 31),
                Concept = GetCellString(row, 32),
                Date1 = GetCellString(row, 33),
                Config = GetCellString(row, 34),
                Date2 = GetCellString(row, 35),
                ColVide2 = GetCellString(row, 36),
                MajCodePeremption101214 = GetCellString(row, 37),
                Statut041029042021 = GetCellString(row, 38),
                StatutArticle2 = GetCellString(row, 39),
                DebutValidite2 = GetCellString(row, 40),
                IsArchived = false,
                CreatedAt = now,
                UpdatedAt = now
            };

            batch.Add(article);
            if (batch.Count >= batchSize)
            {
                context.Articles.AddRange(batch);
                context.SaveChanges();
                imported += batch.Count;
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            context.Articles.AddRange(batch);
            context.SaveChanges();
            imported += batch.Count;
        }

        context.ChangeTracker.AutoDetectChangesEnabled = true;

        return new ImportResult(imported, skipped);
    }

    private static string? GetCellString(IXLRow row, int index)
    {
        var cell = row.Cell(index);
        var value = cell.GetValue<string>().Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static DateTime? GetCellDate(IXLRow row, int index)
    {
        var cell = row.Cell(index);
        if (cell.IsEmpty())
        {
            return null;
        }

        if (cell.DataType == XLDataType.DateTime)
        {
            return cell.GetDateTime();
        }

        if (cell.DataType == XLDataType.Number)
        {
            var number = cell.GetValue<double>();
            if (number > 0)
            {
                return DateTime.FromOADate(number);
            }
        }

        var text = cell.GetValue<string>().Trim();
        if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
        {
            return parsed;
        }

        return null;
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
    }

    private static string? ResolveExcelPath(string repoRoot, string? excelPath)
    {
        if (!string.IsNullOrWhiteSpace(excelPath))
        {
            var resolved = Path.IsPathRooted(excelPath)
                ? excelPath
                : Path.Combine(repoRoot, excelPath);
            return File.Exists(resolved) ? resolved : null;
        }

        var xlsxFiles = Directory.GetFiles(repoRoot, "*.xlsx", SearchOption.TopDirectoryOnly);
        return xlsxFiles.Length == 1 ? xlsxFiles[0] : null;
    }

    private static string ResolveConnectionString(
        string repoRoot,
        string? connectionString,
        string? configPath,
        string? siteCode)
    {
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        var resolvedConfigPath = configPath;
        if (string.IsNullOrWhiteSpace(resolvedConfigPath))
        {
            resolvedConfigPath = Path.Combine(repoRoot, "BonDeCommande.API", "appsettings.DEBUG.json");
        }

        if (File.Exists(resolvedConfigPath))
        {
            var code = string.IsNullOrWhiteSpace(siteCode) ? DefaultSiteCode : siteCode;
            var fromConfig = TryReadConnectionString(resolvedConfigPath, code);
            if (!string.IsNullOrWhiteSpace(fromConfig))
            {
                return fromConfig;
            }
        }

        return DefaultConnectionString;
    }

    private static string? TryReadConnectionString(string configPath, string siteCode)
    {
        using var stream = File.OpenRead(configPath);
        using var document = JsonDocument.Parse(stream);
        var key = $"ConnectionStrings_{siteCode}";
        if (!document.RootElement.TryGetProperty(key, out var section))
        {
            return null;
        }

        if (section.ValueKind == JsonValueKind.Object && section.TryGetProperty("Data", out var data))
        {
            return data.GetString();
        }

        return null;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BonDeCommande.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    private static void PrintHelp()
    {
        Console.WriteLine("Usage: dotnet run --project BonDeCommande.ArticlesImport -- [options]");
        Console.WriteLine("Options:");
        Console.WriteLine("  --excel <path>            Path to the Excel file.");
        Console.WriteLine("  --sheet <name>            Sheet name (default: BaseArticle).");
        Console.WriteLine("  --connection-string <cs>  SQL Server connection string.");
        Console.WriteLine("  --config <path>           Path to appsettings JSON for connection string lookup.");
        Console.WriteLine("  --site <code>             Site code for connection string (default: CEN).");
        Console.WriteLine("  --batch-size <n>           Rows per batch (default: 500).");
        Console.WriteLine("  --max-rows <n>            Max number of data rows to import.");
        Console.WriteLine("  --no-replace              Do not delete existing article data.");
        Console.WriteLine("  --help                    Show help.");
    }

    private sealed record ImportResult(int Imported, int Skipped);

    private sealed record ImportOptions(
        string? ExcelPath,
        string? SheetName,
        string? ConnectionString,
        string? ConfigPath,
        string? SiteCode,
        int BatchSize,
        int? MaxRows,
        bool ReplaceData,
        bool ShowHelp)
    {
        public static ImportOptions Parse(string[] args)
        {
            string? excelPath = null;
            string? sheetName = null;
            string? connectionString = null;
            string? configPath = null;
            string? siteCode = null;
            var batchSize = 500;
            int? maxRows = null;
            var replaceData = true;
            var showHelp = false;

            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (arg.Equals("--help", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-h", StringComparison.OrdinalIgnoreCase))
                {
                    showHelp = true;
                    continue;
                }

                if (arg.Equals("--no-replace", StringComparison.OrdinalIgnoreCase))
                {
                    replaceData = false;
                    continue;
                }

                string? next = i + 1 < args.Length ? args[i + 1] : null;
                if (arg.Equals("--excel", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(next))
                {
                    excelPath = next;
                    i++;
                    continue;
                }

                if (arg.Equals("--sheet", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(next))
                {
                    sheetName = next;
                    i++;
                    continue;
                }

                if (arg.Equals("--connection-string", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(next))
                {
                    connectionString = next;
                    i++;
                    continue;
                }

                if (arg.Equals("--config", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(next))
                {
                    configPath = next;
                    i++;
                    continue;
                }

                if (arg.Equals("--site", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(next))
                {
                    siteCode = next;
                    i++;
                    continue;
                }

                if (arg.Equals("--batch-size", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(next))
                {
                    if (int.TryParse(next, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                    {
                        batchSize = Math.Max(1, parsed);
                    }
                    i++;
                }

                if (arg.Equals("--max-rows", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(next))
                {
                    if (int.TryParse(next, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                    {
                        maxRows = Math.Max(1, parsed);
                    }
                    i++;
                }
            }

            return new ImportOptions(
                excelPath,
                sheetName,
                connectionString,
                configPath,
                siteCode,
                batchSize,
                maxRows,
                replaceData,
                showHelp);
        }
    }
}
