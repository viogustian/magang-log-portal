using System.Net;
using System.Text;
using System.Text.Json;
using MagangLog.Desktop.Forms;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using MagangLog.Desktop.Theme;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class SettingsFormTests
{
    private static void RunSta(Action action)
    {
        Exception? ex = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                ex = e;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (ex != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex).Throw();
        }
    }

    private static async Task RunStaAsync(Func<Task> action)
    {
        var tcs = new TaskCompletionSource();
        var thread = new Thread(() =>
        {
            try
            {
                action().GetAwaiter().GetResult();
                tcs.SetResult();
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await tcs.Task;
    }

    [Fact]
    public void TestSettingsForm_InitializesVerticalSidebarAndKeyboardBindings()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();

            Assert.Equal("Pengaturan Konfigurasi: MagangLog Portal", form.Text);
            Assert.True(form.Width >= 820);
            Assert.True(form.Height >= 620);
            Assert.Same(form.CancelActionButton, form.CancelButton);
            Assert.Equal(7, form.CategoryCount);
            Assert.Equal(new[]
            {
                "WorkProfile & Aplikasi",
                "Folder Proyek",
                "Sumber Data & Privasi",
                "Mode Pengiriman",
                "Penjadwalan",
                "Antigravity CLI & Portal",
                "Requirement"
            }, form.CategoryNames);

            Assert.Equal(0, form.SelectedIndex);
            form.SelectCategory(5);
            Assert.Equal(5, form.SelectedIndex);
            Assert.Equal(AppTheme.NavySoftBg, form.SidebarButtons[5].BackColor);
            Assert.Equal(AppTheme.SurfaceSubtle, form.SidebarButtons[0].BackColor);

            var inactiveContrast = AppTheme.GetContrastRatio(AppTheme.InkSecondary, AppTheme.SurfaceSubtle);
            Assert.True(inactiveContrast >= 4.5, $"Sidebar inactive contrast {inactiveContrast:F2}:1 < 4.5:1");

            Assert.DoesNotContain("\u2014", form.Text);
            foreach (var ctrl in CollectControls(form))
            {
                if (string.IsNullOrEmpty(ctrl.Text)) continue;
                Assert.DoesNotContain("\u2014", ctrl.Text);
                Assert.DoesNotContain("AI Studio", ctrl.Text);
                Assert.DoesNotContain("API Key", ctrl.Text, StringComparison.OrdinalIgnoreCase);
            }
        });
    }

    [Fact]
    public void TestSettingsForm_PopulateFromConfig_MapsSectionsCorrectly()
    {
        RunSta(() =>
        {
            var config = new SaveConfigRequest
            {
                Review = new ReviewSettingsDto { Mode = "notify" },
                Sources = new SourcesSettingsDto
                {
                    Git = new GitSourceSettingsDto
                    {
                        Enabled = true,
                        Repositories = new List<string> { @"C:\Projects\Alpha" }
                    },
                    App = new AppSourceSettingsDto { Enabled = true },
                    Browser = new BrowserSourceSettingsDto
                    {
                        Enabled = true,
                        AllowDomains = new List<string> { "github.com", "learn.microsoft.com" }
                    }
                },
                WorkProfile = new WorkProfile
                {
                    ProfileName = "Fullstack Developer",
                    NaturalDescription = "Mengerjakan frontend React dan backend C# API",
                    Applications = new List<ApplicationConfig>
                    {
                        new()
                        {
                            Name = "Fullstack Tools",
                            ProcessNames = new List<string> { "devenv.exe", "Code.exe" },
                            FileExtensions = new List<string> { ".cs", ".tsx", ".ts" }
                        }
                    },
                    BrowserDomains = new List<string> { "github.com", "learn.microsoft.com" }
                },
                Llm = new LlmSettingsDto
                {
                    Provider = "agy",
                    Model = "gemini-2.5-pro"
                }
            };

            using var form = new SettingsForm();
            form.PopulateFromConfig(config);

            Assert.Equal("Fullstack Developer", form.ProfileName);
            Assert.Equal("Mengerjakan frontend React dan backend C# API", form.NaturalDescription);
            Assert.Contains("devenv.exe", form.Keywords);
            Assert.Contains("Code.exe", form.Keywords);
            Assert.Contains(".cs", form.GetFileExtensions());
            Assert.Contains(".tsx", form.GetFileExtensions());

            Assert.True(form.GitEnabled);
            Assert.True(form.AppEnabled);
            Assert.True(form.BrowserEnabled);
            Assert.Equal("jarang", form.GitFrequency);
            Assert.Contains("github.com", form.GetAllowDomains());
            Assert.Contains("learn.microsoft.com", form.GetAllowDomains());

            Assert.Equal("notify", form.ReviewMode);
            Assert.False(form.IsAutoWarningVisible);
            Assert.True(form.IsGuardrailSatisfied);

            Assert.Equal("gemini-2.5-pro", form.SelectedAgyModel);
        });
    }

    [Fact]
    public void TestSettingsForm_AutoModeGuardrail_RequiresConfirmation()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();
            form.ProfileName = "Software Engineer";

            form.ReviewMode = "review";
            Assert.False(form.IsAutoWarningVisible);
            Assert.True(form.IsGuardrailSatisfied);

            form.ReviewMode = "auto";
            Assert.True(form.IsAutoWarningVisible);
            Assert.False(form.AutoConfirmed);
            Assert.False(form.IsGuardrailSatisfied);

            var valid = form.ValidateTabs(out var error);
            Assert.False(valid);
            Assert.Contains("otomatis", error?.ToLowerInvariant());

            form.AutoConfirmed = true;
            Assert.True(form.IsGuardrailSatisfied);
            valid = form.ValidateTabs(out error);
            Assert.True(valid);
        });
    }

    [Fact]
    public void TestSettingsForm_DomainAllowlistParsing_CleansAndDeduplicates()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();

            form.AllowDomainsRawText = "  https://github.com/ \r\n learn.microsoft.com\n\nSTACKOVERFLOW.COM;\r\n  github.com  ";
            var parsed = form.GetAllowDomains();

            Assert.Equal(3, parsed.Count);
            Assert.Contains("github.com", parsed);
            Assert.Contains("learn.microsoft.com", parsed);
            Assert.Contains("stackoverflow.com", parsed);

            form.SetAllowDomains(new[] { "agrinesia.co.id", "gitlab.com" });
            Assert.Contains("agrinesia.co.id", form.AllowDomainsRawText);
            Assert.Contains("gitlab.com", form.AllowDomainsRawText);
        });
    }

    [Fact]
    public void TestSettingsForm_FileExtensionParsing_NormalizesDotPrefix()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();

            form.FileExtensionsRawText = "cs, .py, fig,  .pbix; ts ";
            var exts = form.GetFileExtensions();

            Assert.Equal(5, exts.Count);
            Assert.Contains(".cs", exts);
            Assert.Contains(".py", exts);
            Assert.Contains(".fig", exts);
            Assert.Contains(".pbix", exts);
            Assert.Contains(".ts", exts);
        });
    }

    [Fact]
    public void TestSettingsForm_ApplyToConfig_WritesAgyProviderAndOmitsApiKey()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();

            form.ProfileName = "Backend Engineer";
            form.NaturalDescription = "Membangun REST API FastAPI dan C#";
            form.AddKeyword("fastapi");
            form.AddKeyword("dotnet");
            form.SetFileExtensions(new[] { ".py", ".cs" });
            form.GitFrequency = "sering";
            form.GitEnabled = true;
            form.AppEnabled = true;
            form.BrowserEnabled = false;
            form.SetAllowDomains(new[] { "github.com", "pypi.org" });
            form.ReviewMode = "review";
            form.SelectedAgyModel = string.Empty;

            var targetConfig = new SaveConfigRequest
            {
                Llm = new LlmSettingsDto { TimeoutSeconds = 240 }
            };
            form.ApplyToConfig(targetConfig);

            Assert.Equal("review", targetConfig.Review.Mode);
            Assert.True(targetConfig.Sources.Git.Enabled);
            Assert.True(targetConfig.Sources.App.Enabled);
            Assert.False(targetConfig.Sources.Browser.Enabled);
            Assert.Contains("github.com", targetConfig.Sources.Browser.AllowDomains);
            Assert.Contains("pypi.org", targetConfig.Sources.Browser.AllowDomains);
            Assert.NotNull(targetConfig.WorkProfile);
            Assert.Equal("Backend Engineer", targetConfig.WorkProfile.ProfileName);

            Assert.Equal("agy", targetConfig.Llm.Provider);
            Assert.Equal(string.Empty, targetConfig.Llm.Model);
            Assert.Equal(240, targetConfig.Llm.TimeoutSeconds);
            Assert.Null(targetConfig.Llm.ApiKey);

            var json = JsonSerializer.Serialize(targetConfig);
            using var doc = JsonDocument.Parse(json);
            var llm = doc.RootElement.GetProperty("llm");
            Assert.Equal("agy", llm.GetProperty("provider").GetString());
            Assert.Equal(string.Empty, llm.GetProperty("model").GetString());
            Assert.False(llm.TryGetProperty("api_key", out _));
            Assert.False(llm.TryGetProperty("temperature", out _));
        });
    }

    [Fact]
    public void TestSettingsForm_ValidateTabs_FailsWhenProfileNameIsEmpty()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();
            form.ProfileName = "   ";

            var valid = form.ValidateTabs(out var error);
            Assert.False(valid);
            Assert.Contains("WorkProfile", error);
            Assert.Equal(0, form.SelectedIndex);
        });
    }

    [Fact]
    public async Task TestSettingsForm_LoadInitialDataAsync_PopulatesPresetsConfigAndAgy()
    {
        var presetsJson = """
        [
            {
                "profile_name": "Frontend Designer",
                "natural_description": "Membuat wireframe dan UI",
                "applications": [
                    {
                        "name": "Design Suite",
                        "process_names": ["Figma.exe", "Photoshop.exe"],
                        "file_extensions": [".fig", ".psd"]
                    }
                ],
                "browser_domains": ["figma.com", "dribbble.com"]
            }
        ]
        """;

        var configJson = """
        {
            "review": { "mode": "review" },
            "sources": {
                "git": { "enabled": true, "repositories": [] },
                "app": { "enabled": true },
                "browser": { "enabled": false, "allow_domains": ["figma.com"] }
            },
            "work_profile": {
                "profile_name": "Frontend Designer",
                "natural_description": "Membuat wireframe dan UI",
                "applications": [
                    {
                        "name": "Design Suite",
                        "process_names": ["Figma.exe", "Photoshop.exe"],
                        "file_extensions": [".fig", ".psd"]
                    }
                ],
                "browser_domains": ["figma.com"]
            },
            "llm": { "provider": "agy", "model": "" }
        }
        """;

        var agyStatusJson = """
        {
            "installed": true,
            "version": "1.6.6",
            "authenticated": true,
            "account": "intern@example.com",
            "status": "ready",
            "message": "Siap."
        }
        """;

        var agyModelsJson = """
        {
            "models": [
                { "id": "gemini-2.5-pro", "display_name": "Gemini 2.5 Pro", "is_recommended": true }
            ],
            "active_model": "gemini-2.5-pro",
            "source": "agy"
        }
        """;

        var handler = new MockHttpMessageHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.Contains("/presets"))
                return JsonOk(presetsJson);
            if (path.Contains("/config"))
                return JsonOk(configJson);
            if (path.EndsWith("/agy-status"))
                return JsonOk(agyStatusJson);
            if (path.EndsWith("/agy-models"))
                return JsonOk(agyModelsJson);
            return JsonOk("{}");
        });

        var client = new BackendApiClient(new HttpClient(handler));

        await RunStaAsync(async () =>
        {
            using var form = new SettingsForm(client);
            await form.LoadInitialDataAsync();

            Assert.True(form.PresetsComboBox.Items.Count >= 2);
            Assert.Equal("Frontend Designer", form.ProfileName);
            Assert.Contains("Figma.exe", form.Keywords);
            Assert.Contains(".fig", form.GetFileExtensions());

            Assert.True(form.IsAgyReady);
            Assert.Equal("1.6.6", form.AgyVersionValueLabel.Text);
            Assert.Equal("intern@example.com", form.AgyAccountValueLabel.Text);
            Assert.Equal(string.Empty, form.SelectedAgyModel);
            Assert.Equal(SettingsForm.AutoModelDisplayLabel, form.AgyModelComboBox.Items[0]!.ToString());
            Assert.True(form.LoginAgyButton.Enabled);
        });
    }

    [Fact]
    public async Task TestSettingsForm_PredictProfileAiAsync_UpdatesKeywordsFromBackend()
    {
        var predictJson = """
        {
            "source": "agy",
            "profile": {
                "profile_name": "Data Analyst",
                "natural_description": "Analisis query SQL dan visualisasi PowerBI",
                "applications": [
                    {
                        "name": "BI Tools",
                        "process_names": ["PBIDesktop.exe", "dbeaver.exe"],
                        "file_extensions": [".pbix", ".sql"]
                    }
                ],
                "browser_domains": ["tableau.com"]
            }
        }
        """;

        var handler = new MockHttpMessageHandler(predictJson);
        var client = new BackendApiClient(new HttpClient(handler));

        await RunStaAsync(async () =>
        {
            using var form = new SettingsForm(client);
            form.NaturalDescription = "Analisis query SQL dan visualisasi PowerBI";

            await form.PredictProfileAiAsync();

            Assert.Equal("Data Analyst", form.ProfileName);
            Assert.Contains("PBIDesktop.exe", form.Keywords);
            Assert.Contains("dbeaver.exe", form.Keywords);
            Assert.Contains(".pbix", form.GetFileExtensions());
            Assert.Contains(".sql", form.GetFileExtensions());
            Assert.True(form.IsAiBannerVisible);
            Assert.Contains("Berhasil", form.AiBannerLabel.Text);
        });
    }

    [Fact]
    public void TestSettingsForm_SchedulerTimeValidation_RejectsInvalidHours()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();
            form.ProfileName = "QA Tester";
            form.SchedulerEnabled = true;

            form.ReviewTime = "16:30";
            form.ResumeTime = "20:00";
            form.SetWorkdays(new[] { "mon", "tue", "wed", "thu", "fri" });
            Assert.True(form.ValidateTabs(out var error));

            form.ReviewTime = "21:00";
            form.ResumeTime = "20:00";
            Assert.False(form.ValidateTabs(out error));
            Assert.Contains("eksekusi", error?.ToLowerInvariant());
            Assert.Equal(4, form.SelectedIndex);

            form.ReviewTime = "16:30";
            form.ResumeTime = "20:00";
            form.SetWorkdays(Array.Empty<string>());
            Assert.False(form.ValidateTabs(out error));
            Assert.Contains("hari kerja", error?.ToLowerInvariant());
        });
    }

    [Fact]
    public void TestSettingsForm_QuickWorkdayButtons()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();

            form.SelectWeekdaysOnly();
            var days = form.GetActiveWorkdays();
            Assert.Equal(5, days.Count);
            Assert.Contains("mon", days);
            Assert.Contains("fri", days);
            Assert.DoesNotContain("sat", days);
            Assert.DoesNotContain("sun", days);

            form.SelectAllWorkdays();
            days = form.GetActiveWorkdays();
            Assert.Equal(7, days.Count);
            Assert.Contains("sat", days);
            Assert.Contains("sun", days);
        });
    }

    [Fact]
    public async Task TestSettingsForm_AgyLoginAndModelSelection()
    {
        var authenticated = false;
        var handler = new MockHttpMessageHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/agy-login"))
            {
                authenticated = true;
                return JsonOk("""{"success": true, "authenticated": true, "account": "vio@example.com", "message": "OK"}""");
            }
            if (path.EndsWith("/agy-status"))
            {
                return JsonOk($$"""
                {
                    "installed": true,
                    "version": "1.6.6",
                    "authenticated": {{(authenticated ? "true" : "false")}},
                    "account": {{(authenticated ? "\"vio@example.com\"" : "null")}},
                    "status": "{{(authenticated ? "ready" : "not_authenticated")}}",
                    "message": "{{(authenticated ? "Siap." : "Belum login.")}}"
                }
                """);
            }
            if (path.EndsWith("/agy-models"))
            {
                return JsonOk("""
                {
                    "models": [
                        { "id": "gemini-2.5-pro", "display_name": "Gemini 2.5 Pro", "is_recommended": true }
                    ],
                    "active_model": "gemini-2.5-pro",
                    "source": "agy"
                }
                """);
            }
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var client = new BackendApiClient(new HttpClient(handler));

        await RunStaAsync(async () =>
        {
            using var form = new SettingsForm(client);
            await form.RefreshAgyStatusAsync();
            Assert.False(form.IsAgyReady);
            Assert.True(form.LoginAgyButton.Enabled);

            var ok = await form.LaunchAgyLoginAsync();
            Assert.True(ok);
            Assert.True(form.IsAgyReady);
            Assert.Equal("vio@example.com", form.AgyAccountValueLabel.Text);
            Assert.Equal(string.Empty, form.SelectedAgyModel);

            form.SelectedAgyModel = "gemini-2.5-pro";
            var req = new SaveConfigRequest();
            form.ApplyToConfig(req);
            Assert.Equal("agy", req.Llm.Provider);
            Assert.Equal("gemini-2.5-pro", req.Llm.Model);
            Assert.Null(req.Llm.ApiKey);
        });
    }

    [Fact]
    public async Task TestSettingsForm_SimpanSemuaPengaturan_OrchestratesFullSaveWithoutApiKey()
    {
        string? savedPayload = null;
        var handler = new MockHttpMessageHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath.EndsWith("/api/setup/save"))
            {
                using var reader = new StreamReader(req.Content!.ReadAsStream(), Encoding.UTF8);
                savedPayload = reader.ReadToEnd();
            }
            return JsonOk("""{"success": true, "saved_at": "2026-11-10T11:00:00Z"}""");
        });
        var client = new BackendApiClient(new HttpClient(handler));

        await RunStaAsync(async () =>
        {
            using var form = new SettingsForm(client);

            form.ProfileName = "Software Engineer";
            form.NaturalDescription = "Backend Developer C# & Python";
            form.AddKeyword("devenv.exe");
            form.SetFileExtensions(new[] { ".cs", ".py" });
            form.GitFrequency = "sering";
            form.GitEnabled = true;
            form.AppEnabled = true;
            form.BrowserEnabled = false;
            form.ReviewMode = "review";
            form.SchedulerEnabled = true;
            form.ReviewTime = "16:30";
            form.ResumeTime = "20:00";
            form.SelectWeekdaysOnly();
            form.SelectedAgyModel = "gemini-2.5-pro";
            form.NotifyToast = true;

            var saved = await form.SaveAllSettingsAsync();
            Assert.True(saved);
            Assert.Equal(2, handler.SentRequests.Count);
            Assert.Equal(HttpMethod.Post, handler.SentRequests[0].Method);
            Assert.EndsWith("/api/setup/save", handler.SentRequests[0].RequestUri!.AbsolutePath);
            Assert.Equal(HttpMethod.Post, handler.SentRequests[1].Method);
            Assert.EndsWith("/api/setup/register-scheduler", handler.SentRequests[1].RequestUri!.AbsolutePath);

            Assert.NotNull(savedPayload);
            using var doc = JsonDocument.Parse(savedPayload);
            var llm = doc.RootElement.GetProperty("llm");
            Assert.Equal("agy", llm.GetProperty("provider").GetString());
            Assert.Equal("gemini-2.5-pro", llm.GetProperty("model").GetString());
            Assert.False(llm.TryGetProperty("api_key", out _));
        });
    }

    [Fact]
    public async Task TestSettingsForm_SaveAllSettingsAsync_HandlesBackendErrorGracefully()
    {
        var handler = new MockHttpMessageHandler("Internal Server Error", HttpStatusCode.InternalServerError);
        var client = new BackendApiClient(new HttpClient(handler));

        await RunStaAsync(async () =>
        {
            using var form = new SettingsForm(client);
            form.ProfileName = "Developer";
            form.ReviewMode = "review";
            form.SchedulerEnabled = false;

            var result = await form.SaveAllSettingsAsync();
            Assert.False(result);
        });
    }

    [Fact]
    public async Task TestSettingsForm_SchedulerDetails_DisplaysStatusProperly()
    {
        var cannedJson = """
        {
            "status": "registered",
            "is_registered": true,
            "review_task_name": "MagangLog-Review",
            "resume_task_name": "MagangLog-Resume",
            "review_time": "16:30",
            "resume_time": "20:00",
            "diagnostic_message": "Tugas otomatis aktif terdaftar."
        }
        """;

        var handler = new MockHttpMessageHandler(cannedJson);
        var client = new BackendApiClient(new HttpClient(handler));

        await RunStaAsync(async () =>
        {
            using var form = new SettingsForm(client);
            await form.RefreshSchedulerStatusAsync();

            Assert.Contains("Terdaftar Aktif", form.SchedulerStatusText);
            Assert.Contains("MagangLog-Review", form.SchedulerDetailsText);
            Assert.Contains("MagangLog-Resume", form.SchedulerDetailsText);
        });
    }

    [Fact]
    public async Task TestSettingsForm_AgyNotInstalledAndRefreshModelsError()
    {
        var handler = new MockHttpMessageHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath.EndsWith("/agy-models"))
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }
            return JsonOk("""{"installed": false, "authenticated": false, "status": "not_installed", "message": "Belum terpasang.", "install_command": "winget install Google.Antigravity"}""");
        });
        var client = new BackendApiClient(new HttpClient(handler));

        await RunStaAsync(async () =>
        {
            using var form = new SettingsForm(client);
            await form.RefreshAgyStatusAsync();

            Assert.False(form.IsAgyReady);
            Assert.Equal("Belum Terpasang", form.AgyStatusPillLabel.Text);
            Assert.False(form.LoginAgyButton.Enabled);
            Assert.False(form.RefreshAgyModelsButton.Enabled);

            await form.RefreshAgyModelsAsync();
            Assert.Contains("Daftar model belum dapat dimuat", form.AgyStatusMessageLabel.Text);
        });
    }

    [Fact]
    public void TestSettingsForm_SidebarSupportsArrowNavigation()
    {
        RunSta(() =>
        {
            using var form = new SettingsForm();
            form.CreateControl();

            // Simulate arrow navigation via public SelectCategory wrap-around & sidebar button TabIndex order
            for (int i = 0; i < form.CategoryCount; i++)
            {
                Assert.True(form.SidebarButtons[i].TabStop);
                Assert.Equal(i, form.SidebarButtons[i].TabIndex);
                Assert.Equal(form.CategoryNames[i], form.SidebarButtons[i].AccessibleName);
            }

            form.SelectCategory(5);
            Assert.Equal(5, form.SelectedIndex);
            form.SelectCategory(0);
            Assert.Equal(0, form.SelectedIndex);
        });
    }

    private static HttpResponseMessage JsonOk(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private static IEnumerable<Control> CollectControls(Control root)
    {
        yield return root;
        foreach (Control child in root.Controls)
        {
            foreach (var nested in CollectControls(child))
            {
                yield return nested;
            }
        }
    }
}
