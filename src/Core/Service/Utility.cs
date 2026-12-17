
using Cloud5mins.ShortenerTools.Core.Domain;
using Cloud5mins.ShortenerTools.Core.Service;
using System.Security.Cryptography;
using CsvHelper;



namespace Cloud5mins.ShortenerTools;
public static class Utility
{
    //reshuffled for randomisation, same unique characters just jumbled up, you can replace with your own version
    private const string ConversionCode = "FjTG0s5dgWkbLf_8etOZqMzNhmp7u6lUJoXIDiQB9-wRxCKyrPcv4En3Y21aASHV";

    public const int DefaultCodeLength = 7;
    public const int MinCodeLength = 4;
    public const int MaxCodeLength = 32;
    private const int MaxAttempts = 10;

    // Length of generated (non-vanity) codes. The value saved from the admin tool wins over
    // the "NonVanityCodeLength" app setting, which wins over the default.
    public static int GetCodeLength(int? savedLength = null)
    {
        if (savedLength is null && int.TryParse(Environment.GetEnvironmentVariable("NonVanityCodeLength"), out var configured))
            savedLength = configured;

        return Math.Clamp(savedLength ?? DefaultCodeLength, MinCodeLength, MaxCodeLength);
    }

    public static async Task<string> GetValidEndUrl(string vanity, IAzStrorageTablesService stgHelper)
    {
        if (!string.IsNullOrEmpty(vanity))
            return vanity;

        var settings = await stgHelper.GetSettingsEntity();
        var length = GetCodeLength(settings?.NonVanityCodeLength);
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var code = GenerateRandomCode(length);
            if (!await stgHelper.IfShortUrlEntityExistByVanity(code))
                return code;
        }

        throw new InvalidOperationException("Unable to generate a unique short code.");
    }

    public static string GetShortUrl(string host, string vanity)
    {
        return host + "/" + vanity;
    }

    // Purely random code (no sequential part), unbiased selection from the alphabet.
    public static string GenerateRandomCode(int length)
    {
        return string.Create(length, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = ConversionCode[RandomNumberGenerator.GetInt32(ConversionCode.Length)];
        });
    }


    // Azure Storage Explorer exports are comma separated. Without an explicit separator CsvHelper
    // guesses one, and without MalformedData.Throw it imports badly quoted data instead of failing.
    private static readonly CsvReaderOptions CsvImportOptions = new()
    {
        Separator = ',',
        MalformedData = CsvMalformedDataHandling.Throw
    };

    public async static Task<UrlDetails> ExtractUrlsDataFromCSV(string fileFullName)
    {
        var data = new UrlDetails
        {
            NextId = new NextId(),
            LstShortUrlEntity = new List<ShortUrlEntity>()
        };

        if (fileFullName != null)
        {
            // Treat whitespace-only cells (e.g. an empty Clicks column) as empty so they default to 0
            using var csv = CsvReader.FromFile(fileFullName, CsvImportOptions with { TrimWhitespace = true });
            foreach (var row in csv.GetRecords<UrlsDetailsCsvRecord>())
            {
                if (row.RowKey == "KEY")
                {
                    data.NextId = new NextId
                    {
                        PartitionKey = row.PartitionKey,
                        RowKey = row.RowKey,
                        Id = row.Id ?? 0
                    };
                }
                else
                {
                    data.LstShortUrlEntity.Add(new ShortUrlEntity
                    {
                        PartitionKey = row.PartitionKey,
                        RowKey = row.RowKey,
                        Clicks = row.Clicks ?? 0,
                        Title = row.Title,
                        Url = row.Url,
                        SchedulesPropertyRaw = row.SchedulesPropertyRaw,
                        IsArchived = row.IsArchived ?? false
                    });
                }
            }
        }
        return data;
    }


    public async static Task<List<ClickStatsEntity>> ExtractClickStatsFromCSV(string fileFullName)
    {
        var lstClickStats = new List<ClickStatsEntity>();

        if (fileFullName != null)
        {
            using var csv = CsvReader.FromFile(fileFullName, CsvImportOptions);
            lstClickStats = csv.GetRecords<ClickStatsEntity>().ToList();
        }
        return lstClickStats;
    }
}
