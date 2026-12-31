using System.Text.Json;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class StatusMappingTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public void TestParseTodayStatusResponseFromJson()
    {
        var json = """
        {
            "target_date": "2026-11-10",
            "status": "SUDAH_TERKIRIM",
            "is_workday": true,
            "is_holiday": false,
            "holiday_name": null,
            "has_submitted_entry": true,
            "needs_user_action": false
        }
        """;

        var response = JsonSerializer.Deserialize<TodayStatusResponse>(json, JsonOptions);

        Assert.NotNull(response);
        Assert.Equal("2026-11-10", response.TargetDate);
        Assert.Equal("SUDAH_TERKIRIM", response.Status);
        Assert.True(response.IsWorkday);
        Assert.False(response.IsHoliday);
        Assert.Null(response.HolidayName);
        Assert.True(response.HasSubmittedEntry);
        Assert.False(response.NeedsUserAction);
    }

    [Theory]
    [InlineData("BERHASIL", false, false, DashboardStatus.Berhasil, "Terkirim")]
    [InlineData("SUDAH_TERKIRIM", true, false, DashboardStatus.Berhasil, "Terkirim")]
    [InlineData("TERKIRIM", false, false, DashboardStatus.Berhasil, "Terkirim")]
    [InlineData("SIAP REVIEW", false, false, DashboardStatus.SiapReview, "Siap Ditinjau")]
    [InlineData("SIAP_REVIEW", false, false, DashboardStatus.SiapReview, "Siap Ditinjau")]
    [InlineData("DRAFTED", false, false, DashboardStatus.SiapReview, "Siap Ditinjau")]
    [InlineData("PERLU_REVIEW", false, false, DashboardStatus.SiapReview, "Siap Ditinjau")]
    [InlineData("PERLU_INPUT", false, false, DashboardStatus.PerluInput, "Perlu Catatan")]
    [InlineData("LIBUR", false, true, DashboardStatus.Libur, "Hari Libur")]
    [InlineData("PERLU_TINDAKAN", false, false, DashboardStatus.PerluTindakan, "Perlu Tindakan")]
    [InlineData("ERROR", false, false, DashboardStatus.PerluTindakan, "Perlu Tindakan")]
    public void TestMapStatusStringToEnumAndText(
        string statusStr,
        bool hasSubmitted,
        bool isHoliday,
        DashboardStatus expectedStatus,
        string expectedText)
    {
        var status = DashboardStatusHelper.MapStatus(statusStr, hasSubmitted, isHoliday);
        Assert.Equal(expectedStatus, status);

        var text = DashboardStatusHelper.GetBadgeText(status);
        Assert.Equal(expectedText, text);
        Assert.DoesNotContain("_", text);
    }

    [Fact]
    public void TestStatusColorMappingUsesAppThemeTokens()
    {
        Assert.Equal(AppTheme.Success.Background, DashboardStatusHelper.GetBadgeColor(DashboardStatus.Berhasil));
        Assert.Equal(AppTheme.Info.Background, DashboardStatusHelper.GetBadgeColor(DashboardStatus.SiapReview));
        Assert.Equal(AppTheme.Warning.Background, DashboardStatusHelper.GetBadgeColor(DashboardStatus.PerluInput));
        Assert.Equal(AppTheme.Neutral.Background, DashboardStatusHelper.GetBadgeColor(DashboardStatus.Libur));
        Assert.Equal(AppTheme.Danger.Background, DashboardStatusHelper.GetBadgeColor(DashboardStatus.PerluTindakan));
        Assert.Equal(AppTheme.Danger.Background, DashboardStatusHelper.GetBadgeColor(DashboardStatus.Offline));
    }

    [Fact]
    public void TestOfflineBadgeText()
    {
        var text = DashboardStatusHelper.GetBadgeText(DashboardStatus.Offline);
        Assert.Equal("Server Offline", text);
    }

    [Fact]
    public void TestHolidayWithCustomName()
    {
        var text = DashboardStatusHelper.GetBadgeText(DashboardStatus.Libur, "Hari Raya Idul Fitri");
        Assert.Equal("Hari Libur (Hari Raya Idul Fitri)", text);
    }
}
