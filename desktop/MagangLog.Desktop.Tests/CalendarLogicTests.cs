using System.Text.Json;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class CalendarLogicTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public void TestOctober2026_StartsOnThursday_HasFiveRows()
    {
        var matrix = CalendarGridBuilder.BuildMonthMatrix(2026, 10);

        Assert.Equal(5, matrix.Count);

        Assert.Null(matrix[0][0].DayNumber);
        Assert.Null(matrix[0][1].DayNumber);
        Assert.Null(matrix[0][2].DayNumber);

        Assert.Equal(1, matrix[0][3].DayNumber);
        Assert.Equal("2026-10-01", matrix[0][3].DateString);
        Assert.Equal(3, matrix[0][3].DayOfWeekIndex);

        Assert.Equal(31, matrix[4][5].DayNumber);
        Assert.Equal("2026-10-31", matrix[4][5].DateString);
        Assert.Null(matrix[4][6].DayNumber);
    }

    [Fact]
    public void TestFebruary2026_StartsOnSunday_HasFiveRows()
    {
        var matrix = CalendarGridBuilder.BuildMonthMatrix(2026, 2);

        Assert.Equal(5, matrix.Count);
        for (int i = 0; i < 6; i++)
        {
            Assert.Null(matrix[0][i].DayNumber);
        }

        Assert.Equal(1, matrix[0][6].DayNumber);
        Assert.Equal("2026-02-01", matrix[0][6].DateString);
        Assert.Equal(28, matrix[4][5].DayNumber);
        Assert.Equal("2026-02-28", matrix[4][5].DateString);
        Assert.Null(matrix[4][6].DayNumber);
    }

    [Fact]
    public void TestStatusMappingFromApiData()
    {
        var days = new List<CalendarDayInfo>
        {
            new() { Date = "2026-10-01", DayName = "Kamis", Status = "TERKIRIM" },
            new() { Date = "2026-10-02", DayName = "Jumat", Status = "PENDING" },
            new() { Date = "2026-10-03", DayName = "Sabtu", Status = "LIBUR" },
            new() { Date = "2026-10-04", DayName = "Minggu", Status = "LIBUR" },
            new() { Date = "2026-10-05", DayName = "Senin", Status = "TERKUNCI" }
        };

        var matrix = CalendarGridBuilder.BuildMonthMatrix(2026, 10, days);

        Assert.Equal("TERKIRIM", matrix[0][3].Status);
        Assert.Equal("PENDING", matrix[0][4].Status);
        Assert.Equal("LIBUR", matrix[0][5].Status);
        Assert.Equal("LIBUR", matrix[0][6].Status);
        Assert.Equal("TERKUNCI", matrix[1][0].Status);
    }

    [Fact]
    public void TestCalendarColorMappingUsesAppThemeTokens()
    {
        Assert.Equal(AppTheme.Success.Background, CalendarColorMapper.GetStatusColor("TERKIRIM"));
        Assert.Equal(AppTheme.Success.Background, CalendarColorMapper.GetStatusColor("BERHASIL"));
        Assert.Equal(AppTheme.Warning.Background, CalendarColorMapper.GetStatusColor("PENDING"));
        Assert.Equal(AppTheme.Warning.Background, CalendarColorMapper.GetStatusColor("KOSONG"));
        Assert.Equal(AppTheme.Neutral.Background, CalendarColorMapper.GetStatusColor("LIBUR"));
        Assert.Equal(AppTheme.Danger.Background, CalendarColorMapper.GetStatusColor("TERKUNCI"));
        Assert.Equal(AppTheme.Surface, CalendarColorMapper.GetStatusColor("UNKNOWN"));
    }

    [Fact]
    public void TestDeserializeMonthCalendarResponse()
    {
        var json = """
        {
            "days": [
                {
                    "date": "2026-10-01",
                    "day_name": "Kamis",
                    "status": "TERKIRIM",
                    "entry_id": "entry-2026-10-01"
                },
                {
                    "date": "2026-10-02",
                    "day_name": "Jumat",
                    "status": "PENDING",
                    "entry_id": null
                }
            ]
        }
        """;

        var res = JsonSerializer.Deserialize<MonthCalendarResponse>(json, JsonOptions);
        Assert.NotNull(res);
        Assert.Equal(2, res.Days.Count);
        Assert.Equal("2026-10-01", res.Days[0].Date);
        Assert.Equal("TERKIRIM", res.Days[0].Status);
        Assert.Equal("entry-2026-10-01", res.Days[0].EntryId);
    }
}
