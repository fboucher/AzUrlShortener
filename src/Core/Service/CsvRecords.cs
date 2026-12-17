using Cloud5mins.ShortenerTools.Core.Domain;
using CsvHelper;

namespace Cloud5mins.ShortenerTools.Core.Service;

// Shapes of the CSV files exported by Azure Storage Explorer. CsvHelper generates their mappers
// at compile time. Every column is optional.

// A row of the UrlsDetails table: either a short URL or, when RowKey is "KEY", the next id.
[CsvRecord]
internal sealed partial class UrlsDetailsCsvRecord
{
    [CsvColumn(Optional = true)] public string PartitionKey { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public string RowKey { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public string Url { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public string Title { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public int? Clicks { get; set; }
    [CsvColumn(Optional = true)] public bool? IsArchived { get; set; }
    [CsvColumn(Optional = true)] public string SchedulesPropertyRaw { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public int? Id { get; set; }
}

[CsvRecordMap(typeof(ClickStatsEntity))]
internal sealed partial class ClickStatsCsvMap
{
    [CsvColumn(Optional = true)] public string Datetime { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public string PartitionKey { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public string RowKey { get; set; } = string.Empty;
    [CsvColumn(Optional = true)] public DateTimeOffset? Timestamp { get; set; }
    [CsvIgnore] public Azure.ETag ETag { get; set; }
}
