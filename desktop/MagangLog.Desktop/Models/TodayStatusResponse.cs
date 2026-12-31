using System.Drawing;
using System.Text.Json.Serialization;
using MagangLog.Desktop.Theme;

namespace MagangLog.Desktop.Models;

/// <summary>
/// Status category for local dashboard badge representation.
/// </summary>
public enum DashboardStatus
{
    Berhasil,
    SiapReview,
    PerluInput,
    Libur,
    PerluTindakan,
    Offline
}

/// <summary>
/// DTO model representing response from GET /api/status/today.
/// </summary>
public class TodayStatusResponse
{
    [JsonPropertyName("target_date")]
    public string TargetDate { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("is_workday")]
    public bool IsWorkday { get; set; }

    [JsonPropertyName("is_holiday")]
    public bool IsHoliday { get; set; }

    [JsonPropertyName("holiday_name")]
    public string? HolidayName { get; set; }

    [JsonPropertyName("has_submitted_entry")]
    public bool HasSubmittedEntry { get; set; }

    [JsonPropertyName("needs_user_action")]
    public bool NeedsUserAction { get; set; }
}

/// <summary>
/// Helper mapping backend status payloads to dashboard status categories, badge colors, and labels.
/// </summary>
public static class DashboardStatusHelper
{
    public static readonly Color GreenColor = AppTheme.Success.Background;
    public static readonly Color BlueColor = AppTheme.Info.Background;
    public static readonly Color YellowColor = AppTheme.Warning.Background;
    public static readonly Color GrayColor = AppTheme.Neutral.Background;
    public static readonly Color RedColor = AppTheme.Danger.Background;

    public static DashboardStatus MapStatus(string? statusStr, bool hasSubmitted = false, bool isHoliday = false)
    {
        if (hasSubmitted)
        {
            return DashboardStatus.Berhasil;
        }

        if (isHoliday)
        {
            return DashboardStatus.Libur;
        }

        if (string.IsNullOrWhiteSpace(statusStr))
        {
            return DashboardStatus.PerluInput;
        }

        var normalized = statusStr.Trim().ToUpperInvariant();

        return normalized switch
        {
            "BERHASIL" or "SUDAH_TERKIRIM" or "TERKIRIM" => DashboardStatus.Berhasil,
            "SIAP REVIEW" or "SIAP_REVIEW" or "DRAFTED" or "PERLU_REVIEW" => DashboardStatus.SiapReview,
            "PERLU_INPUT" or "GATED" => DashboardStatus.PerluInput,
            "LIBUR" => DashboardStatus.Libur,
            "PERLU_TINDAKAN" or "ERROR" or "GAGAL" => DashboardStatus.PerluTindakan,
            _ => DashboardStatus.PerluTindakan
        };
    }

    public static StatusColorPair GetBadgePalette(DashboardStatus status)
    {
        return status switch
        {
            DashboardStatus.Berhasil => AppTheme.Success,
            DashboardStatus.SiapReview => AppTheme.Info,
            DashboardStatus.PerluInput => AppTheme.Warning,
            DashboardStatus.Libur => AppTheme.Neutral,
            DashboardStatus.PerluTindakan => AppTheme.Danger,
            DashboardStatus.Offline => AppTheme.Danger,
            _ => AppTheme.Neutral
        };
    }

    public static Color GetBadgeColor(DashboardStatus status) => GetBadgePalette(status).Background;

    public static string GetBadgeText(DashboardStatus status, string? holidayName = null)
    {
        return status switch
        {
            DashboardStatus.Berhasil => "Terkirim",
            DashboardStatus.SiapReview => "Siap Ditinjau",
            DashboardStatus.PerluInput => "Perlu Catatan",
            DashboardStatus.Libur => string.IsNullOrWhiteSpace(holidayName) ? "Hari Libur" : $"Hari Libur ({holidayName})",
            DashboardStatus.PerluTindakan => "Perlu Tindakan",
            DashboardStatus.Offline => "Server Offline",
            _ => "Status Tidak Diketahui"
        };
    }
}
