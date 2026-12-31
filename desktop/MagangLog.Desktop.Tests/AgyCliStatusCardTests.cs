#pragma warning disable xUnit1031

using System.Net;
using System.Text;
using System.Text.Json;
using MagangLog.Desktop.Controls;
using MagangLog.Desktop.Models;
using MagangLog.Desktop.Services;
using Xunit;

namespace MagangLog.Desktop.Tests;

public class AgyCliStatusCardTests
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

    [Fact]
    public async Task LoadStatusAndModelsAsync_ReadyState_ShowsVersionAccountAndAutoDefault()
    {
        await RunStaAsync(async () =>
        {
            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.EndsWith("/api/setup/agy-status"))
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("""
                        {
                            "installed": true,
                            "version": "1.6.6",
                            "executable_path": "C:\\Users\\test\\agy.exe",
                            "authenticated": true,
                            "account": "intern@example.com",
                            "status": "ready",
                            "message": "Antigravity CLI siap digunakan."
                        }
                        """, Encoding.UTF8, "application/json")
                    };
                }

                if (req.RequestUri!.AbsolutePath.EndsWith("/api/setup/agy-models"))
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("""
                        {
                            "models": [
                                { "id": "gemini-2.5-pro", "display_name": "Gemini 2.5 Pro", "is_recommended": true },
                                { "id": "claude-sonnet-4", "display_name": "Claude Sonnet 4", "is_recommended": false }
                            ],
                            "active_model": "gemini-2.5-pro",
                            "source": "agy"
                        }
                        """, Encoding.UTF8, "application/json")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.NotFound);
            });

            using var card = new AgyCliStatusCard(new BackendApiClient(new HttpClient(handler)));
            await card.LoadStatusAndModelsAsync();

            Assert.True(card.IsReady);
            Assert.Equal("Siap", card.StatusPillLabel.Text);
            Assert.Equal("1.6.6", card.VersionValueLabel.Text);
            Assert.Equal("intern@example.com", card.AccountValueLabel.Text);
            Assert.Equal(string.Empty, card.SelectedModel);
            Assert.Equal(AgyCliStatusCard.AutoModelDisplayLabel, card.ModelComboBox.Items[0]!.ToString());
            Assert.Equal(3, card.ModelComboBox.Items.Count);
            Assert.False(card.LoginButton.Enabled);
            Assert.True(card.RecheckButton.Enabled);
        });
    }

    [Fact]
    public async Task RefreshStatusAsync_NotInstalled_ShowsInstallCommandAndBlocksReady()
    {
        await RunStaAsync(async () =>
        {
            var handler = new MockHttpMessageHandler("""
            {
                "installed": false,
                "authenticated": false,
                "status": "not_installed",
                "message": "Antigravity CLI belum ditemukan.",
                "install_command": "winget install Google.Antigravity"
            }
            """);

            using var card = new AgyCliStatusCard(new BackendApiClient(new HttpClient(handler)));
            await card.RefreshStatusAsync();

            Assert.False(card.IsReady);
            Assert.Equal("Belum Terpasang", card.StatusPillLabel.Text);
            Assert.Contains("winget install Google.Antigravity", card.InstallCommandLabel.Text);
            Assert.False(card.LoginButton.Enabled);
        });
    }

    [Fact]
    public async Task LaunchLoginAsync_AuthenticatesAndRefreshesStatus()
    {
        await RunStaAsync(async () =>
        {
            var authenticated = false;
            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.EndsWith("/api/setup/agy-login"))
                {
                    authenticated = true;
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("""
                        {
                            "success": true,
                            "authenticated": true,
                            "account": "intern@example.com",
                            "message": "Login berhasil."
                        }
                        """, Encoding.UTF8, "application/json")
                    };
                }

                if (req.RequestUri!.AbsolutePath.EndsWith("/api/setup/agy-status"))
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent($$"""
                        {
                            "installed": true,
                            "version": "1.6.6",
                            "authenticated": {{(authenticated ? "true" : "false")}},
                            "account": {{(authenticated ? "\"intern@example.com\"" : "null")}},
                            "status": "{{(authenticated ? "ready" : "not_authenticated")}}",
                            "message": "{{(authenticated ? "Siap." : "Belum login.")}}"
                        }
                        """, Encoding.UTF8, "application/json")
                    };
                }

                if (req.RequestUri!.AbsolutePath.EndsWith("/api/setup/agy-models"))
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("""{"models": [], "active_model": "", "source": "agy"}""", Encoding.UTF8, "application/json")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.NotFound);
            });

            using var card = new AgyCliStatusCard(new BackendApiClient(new HttpClient(handler)));
            await card.RefreshStatusAsync();
            Assert.False(card.IsReady);
            Assert.True(card.LoginButton.Enabled);

            var ok = await card.LaunchLoginAsync();
            Assert.True(ok);
            Assert.True(card.IsReady);
            Assert.Equal("intern@example.com", card.AccountValueLabel.Text);
        });
    }
}
