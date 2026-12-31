#pragma warning disable xUnit1031

using System.Net;
using System.Text;
using System.Text.Json;
using MagangLog.Desktop.Forms;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class SetupWizardDialogStep1GeminiTests
{
    private static async Task RunStaAsync(Func<Task> action)
    {
        var tcs = new TaskCompletionSource();
        var thread = new Thread(async () =>
        {
            try
            {
                await action();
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

    private static string BuildOkRequirementsJson() => """
    [
        {
            "name": "Python",
            "min_version": ">=3.12",
            "installed_version": "3.12.0",
            "status": "ok",
            "guidance": {}
        }
    ]
    """;

    [Fact]
    public async Task SetupWizard_Step1_UnreadyAgyBlocksGateEvenWhenRequirementsOk()
    {
        await RunStaAsync(async () =>
        {
            var handler = new MockHttpMessageHandler(BuildOkRequirementsJson());
            var client = new BackendApiClient(new HttpClient(handler));

            using var dialog = new SetupWizardDialog(client);
            await dialog.RequirementPanel.LoadRequirementsAsync();

            dialog.AgyCard.ApplyStatus(new AgyStatusResponse
            {
                Installed = true,
                Authenticated = false,
                Version = "1.6.6",
                Status = "not_authenticated",
                Message = "Belum login."
            });
            dialog.EvaluateGateState();

            Assert.False(dialog.NextButton.Enabled);
            Assert.Contains("Antigravity CLI", dialog.StatusLabel.Text);
        });
    }

    [Fact]
    public async Task SetupWizard_Step1_ReadyAgyAndRequirementsEnableGate()
    {
        await RunStaAsync(async () =>
        {
            var handler = new MockHttpMessageHandler(BuildOkRequirementsJson());
            var client = new BackendApiClient(new HttpClient(handler));

            using var dialog = new SetupWizardDialog(client);
            await dialog.RequirementPanel.LoadRequirementsAsync();

            dialog.AgyCard.ApplyStatus(new AgyStatusResponse
            {
                Installed = true,
                Authenticated = true,
                Version = "1.6.6",
                Account = "intern@example.com",
                Status = "ready"
            });
            dialog.EvaluateGateState();

            Assert.True(dialog.NextButton.Enabled);
            Assert.Contains("siap", dialog.StatusLabel.Text.ToLower());
        });
    }

    [Fact]
    public async Task SetupWizard_Step1_AdvancingToStep2_SavesAgyModelAndReadyToState()
    {
        await RunStaAsync(async () =>
        {
            var handler = new MockHttpMessageHandler("""{"success": true, "saved_at": "2026-11-10T00:00:00Z"}""");
            var client = new BackendApiClient(new HttpClient(handler));

            using var dialog = new SetupWizardDialog(client);
            dialog.AgyCard.ApplyStatus(new AgyStatusResponse
            {
                Installed = true,
                Authenticated = true,
                Version = "1.6.6",
                Account = "intern@example.com",
                Status = "ready"
            });
            dialog.AgyCard.SelectedModel = "gemini-2.5-pro";

            await dialog.HandleNextClickAsync();

            Assert.Equal(1, dialog.CurrentStep);
            Assert.True(dialog.State.AgyReady);
            Assert.Equal("gemini-2.5-pro", dialog.State.AgyModel);
        });
    }

    [Fact]
    public async Task SetupWizard_Step3_PredictsProfileWithoutApiKeyField()
    {
        await RunStaAsync(async () =>
        {
            string? capturedBody = null;
            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.EndsWith("/predict-profile"))
                {
                    capturedBody = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();

                    var respJson = """
                    {
                        "source": "agy",
                        "profile": {
                            "profile_name": "Software Engineer",
                            "natural_description": "Coding",
                            "applications": [
                                {
                                    "name": "VS Code",
                                    "process_names": ["Code.exe"],
                                    "file_extensions": [".cs"]
                                }
                            ]
                        }
                    }
                    """;
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(respJson, Encoding.UTF8, "application/json")
                    };
                }
                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            var client = new BackendApiClient(new HttpClient(handler));
            using var dialog = new SetupWizardDialog(client);

            dialog.GoToStep(2);
            dialog.RolePanel.Description = "Developing backend APIs";
            await dialog.RolePanel.PredictKeywordsAsync();

            Assert.NotNull(capturedBody);
            Assert.DoesNotContain("api_key", capturedBody);
            Assert.Equal("Software Engineer", dialog.RolePanel.KeywordPanel.ProfileName);
            Assert.Contains("Antigravity CLI", dialog.RolePanel.WarningBannerText);
        });
    }

    [Fact]
    public async Task SetupWizard_Step6_PersistsAgyProviderAndModelWithoutApiKey()
    {
        await RunStaAsync(async () =>
        {
            string? capturedPayload = null;
            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.EndsWith("/save"))
                {
                    capturedPayload = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("""{"success": true, "saved_at": "2026-11-10T00:00:00Z"}""", Encoding.UTF8, "application/json")
                    };
                }
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"success": true}""", Encoding.UTF8, "application/json")
                };
            });

            var client = new BackendApiClient(new HttpClient(handler));
            using var dialog = new SetupWizardDialog(client);

            dialog.State.AgyReady = true;
            dialog.State.AgyModel = "gemini-2.5-pro";
            dialog.State.ProjectFolders = new List<string> { @"C:\Repo" };
            dialog.State.ProfileName = "Engineer";
            dialog.State.Keywords = new List<string> { "Code.exe" };

            dialog.GoToStep(5);
            await dialog.HandleNextClickAsync();

            Assert.NotNull(capturedPayload);
            using var doc = JsonDocument.Parse(capturedPayload);
            var llm = doc.RootElement.GetProperty("llm");
            Assert.Equal("agy", llm.GetProperty("provider").GetString());
            Assert.Equal("gemini-2.5-pro", llm.GetProperty("model").GetString());
            Assert.False(llm.TryGetProperty("api_key", out _));
            Assert.False(llm.TryGetProperty("temperature", out _));
        });
    }
}
