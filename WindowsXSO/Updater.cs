using System.Diagnostics;
using System.Text.Json;
using Serilog;

namespace WindowsXSO;

public class Updater {
    public Updater UpdaterClass() => this;
    private static readonly ILogger Logger = Log.ForContext(typeof(Updater));
    private const string GitHubApiUrl = "https://api.github.com/repos/Minty-Labs/WindowsXSO/releases/latest";
    private const string UpdaterDownloadUrl = "https://raw.githubusercontent.com/Minty-Labs/WindowsXSO/main/Resources/Updater.exe";
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

    internal async Task Start(string[]? args = null) {
        try {
            await CheckForUpdates(args);
        }
        catch (Exception e) {
            Logger.Warning(e, "Unexpected error during update check. Continuing startup without updating.");
        }
    }

    private async Task CheckForUpdates(string[]? args = null) {
        using var httpClient = new HttpClient { Timeout = RequestTimeout };
        httpClient.DefaultRequestHeaders.Add("User-Agent", $"Minty-Labs/{Vars.AppName} {Vars.AppVersion}");

        string apiResponse;
        try {
            using var response = await httpClient.GetAsync(GitHubApiUrl);
            if (!response.IsSuccessStatusCode) {
                Logger.Warning(
                    "GitHub returned HTTP {0} ({1}) while checking for updates. This may be an access restriction or API rate limit. Continuing startup.",
                    (int)response.StatusCode,
                    response.ReasonPhrase);
                return;
            }

            apiResponse = await response.Content.ReadAsStringAsync();
        }
        catch (Exception e) {
            Logger.Warning(e, "Unable to check for updates. Continuing startup without updating.");
            return;
        }

        GitHubApiResponseJson.Api? apiResponseJson;
        try {
            apiResponseJson = JsonSerializer.Deserialize<GitHubApiResponseJson.Api>(apiResponse);
        }
        catch (JsonException e) {
            Logger.Warning(e, "GitHub returned an invalid update response. Continuing startup without updating.");
            return;
        }

        if (string.IsNullOrWhiteSpace(apiResponseJson?.tag_name)) {
            Logger.Warning("GitHub returned no release version. Continuing startup without updating.");
            return;
        }

        var latestVersion = apiResponseJson.tag_name;
        if (string.Equals(Vars.AppVersion, latestVersion, StringComparison.OrdinalIgnoreCase)) {
#if DEBUG
            Logger.Debug("You are running the latest version of {0}.", Vars.AppName);
#endif
            return;
        }

        Logger.Warning("Updater is only in English");
        Logger.Information("{0} v{1} is available to download. (Current v{2})", Vars.AppName, latestVersion, Vars.AppVersion);
        if (!Config.Configuration!.AutoUpdate) {
#if DEBUG
            Logger.Debug("Auto Update is disabled.");
#endif
            return;
        }

        Logger.Information("Updating {0} to v{1}", Vars.AppName, latestVersion);

        var updaterFile = Path.Combine(Environment.CurrentDirectory, "Updater.exe");

        try {
            if (!File.Exists(updaterFile)) {
                Logger.Information("Downloading Updater.exe from {0}", UpdaterDownloadUrl);
                var updaterExeBytes = await httpClient.GetByteArrayAsync(UpdaterDownloadUrl);
                await File.WriteAllBytesAsync(updaterFile, updaterExeBytes);
            }
        }
        catch (Exception e) {
            Logger.Warning(e, "Unable to download the updater. Continuing startup without updating.");
            return;
        }

        var processInfo = new ProcessStartInfo {
            Arguments = string.Join(' ', args ?? []),
            FileName = updaterFile,
            WorkingDirectory = Environment.CurrentDirectory,
            UseShellExecute = Config.Configuration.DeveloperVars.UseShellExecute,
            CreateNoWindow = false
        };

        try {
            Config.Configuration.DeveloperVars.WasItUpdated = true;
            Config.Save();

            if (Process.Start(processInfo) == null)
                throw new InvalidOperationException("The updater process could not be started.");
        }
        catch (Exception e) {
            try {
                Config.Configuration.DeveloperVars.WasItUpdated = false;
                Config.Save();
            }
            catch (Exception resetException) {
                Logger.Error(resetException, "Unable to reset the updater state in Config.json.");
            }

            Logger.Warning(e, "Unable to start the updater. Continuing startup without updating.");
            return;
        }

        Logger.Information("Updater started. Closing the current process.");
        Process.GetCurrentProcess().Kill();
    }
}