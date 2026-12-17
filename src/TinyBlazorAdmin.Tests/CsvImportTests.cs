using Cloud5mins.ShortenerTools;

namespace Cloud5mins.ShortenerTools.TinyBlazorAdmin.Tests;

// Covers the CSV files exported by Azure Storage Explorer and imported from the Settings page.
public sealed class CsvImportTests : IDisposable
{
    private readonly string _file = Path.GetTempFileName();

    public void Dispose() => File.Delete(_file);

    private string Csv(params string[] lines)
    {
        File.WriteAllText(_file, string.Join("\r\n", lines));
        return _file;
    }

    [Fact]
    public async Task UrlDetails_ReadsShortUrlsAndNextId()
    {
        var data = await Utility.ExtractUrlsDataFromCSV(Csv(
            "PartitionKey,RowKey,Timestamp,Url,Title,Clicks,IsArchived,SchedulesPropertyRaw,Id",
            "a,abc,2024-01-02T03:04:05.000Z,https://example.com,\"Hello, \"\"World\"\"\",12,true,\"[{\"\"Cron\"\":\"\"* * * * *\"\"}]\",",
            "1,KEY,2024-01-02T03:04:05.000Z,,,,,,1026"));

        var url = Assert.Single(data.LstShortUrlEntity);
        Assert.Equal("a", url.PartitionKey);
        Assert.Equal("abc", url.RowKey);
        Assert.Equal("https://example.com", url.Url);
        Assert.Equal("Hello, \"World\"", url.Title);
        Assert.Equal(12, url.Clicks);
        Assert.True(url.IsArchived);
        Assert.Equal("[{\"Cron\":\"* * * * *\"}]", url.SchedulesPropertyRaw);
        Assert.Equal("1", data.NextId.PartitionKey);
        Assert.Equal(1026, data.NextId.Id);
    }

    [Fact]
    public async Task UrlDetails_DefaultsMissingColumnsAndBlankCells()
    {
        var data = await Utility.ExtractUrlsDataFromCSV(Csv(
            "PartitionKey,RowKey,Url,Clicks",
            "a, abc ,https://example.com,   "));

        var url = Assert.Single(data.LstShortUrlEntity);
        Assert.Equal("abc", url.RowKey);
        Assert.Equal(0, url.Clicks);
        Assert.False(url.IsArchived);
        Assert.Equal(string.Empty, url.Title);
        Assert.Equal(string.Empty, url.SchedulesPropertyRaw);
    }

    [Fact]
    public async Task UrlDetails_DefaultsTrailingFieldsOfShortRow()
    {
        var data = await Utility.ExtractUrlsDataFromCSV(Csv(
            "PartitionKey,RowKey,Url,Title,Clicks,IsArchived",
            "a,abc,https://example.com"));

        var url = Assert.Single(data.LstShortUrlEntity);
        Assert.Equal(string.Empty, url.Title);
        Assert.Equal(0, url.Clicks);
        Assert.False(url.IsArchived);
    }

    [Fact]
    public async Task UrlDetails_RejectsUnterminatedQuote()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => Utility.ExtractUrlsDataFromCSV(Csv(
            "PartitionKey,RowKey,Url,Title",
            "a,abc,https://example.com,\"never closed")));
    }

    [Fact]
    public async Task ClickStats_ReadsRecords()
    {
        var stats = await Utility.ExtractClickStatsFromCSV(Csv(
            "PartitionKey,RowKey,Timestamp,Datetime",
            "abc,11111111,2024-01-02T03:04:05.000Z,2024-01-02 03:04",
            "def,22222222,,2024-02-03 04:05"));

        Assert.Equal(2, stats.Count);
        Assert.Equal("abc", stats[0].PartitionKey);
        Assert.Equal("11111111", stats[0].RowKey);
        Assert.Equal("2024-01-02 03:04", stats[0].Datetime);
        Assert.Equal(new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero), stats[0].Timestamp);
        Assert.Null(stats[1].Timestamp);
    }

    [Fact]
    public async Task ClickStats_AllowsMissingColumns()
    {
        var stats = await Utility.ExtractClickStatsFromCSV(Csv("PartitionKey,RowKey", "abc,11111111"));

        var stat = Assert.Single(stats);
        Assert.Equal(string.Empty, stat.Datetime);
        Assert.Null(stat.Timestamp);
    }

    [Fact]
    public async Task ClickStats_HeaderOnlyFileIsEmpty()
    {
        Assert.Empty(await Utility.ExtractClickStatsFromCSV(Csv("PartitionKey,RowKey,Timestamp,Datetime")));
    }
}
