using System.Diagnostics;
using System.Text.Json;

namespace Updater;

public class Program {
    public static async Task Main(string[]? args = null) {
        Console.Title = "WindowsXSO Updater";

        var mainFile = Path.Combine(Environment.CurrentDirectory, "WindowsXSO.exe");
        var tempFile = Path.Combine(Environment.CurrentDirectory, "WindowsXSO.exe.temp");
        var oldFile = Path.Combine(Environment.CurrentDirectory, "WindowsXSO.exe.old");
        const string gitHubApiUrl = "https://api.github.com/repos/Minty-Labs/WindowsXSO/releases/latest";

        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        httpClient.DefaultRequestHeaders.Add("User-Agent", "Minty-Labs/WindowsXSO-Updater 1.0.0");

        Api? apiResponseJson;
        try {
            using var response = await httpClient.GetAsync(gitHubApiUrl);
            if (!response.IsSuccessStatusCode) {
                Console.WriteLine(
                    "GitHub returned HTTP {0} ({1}). Skipping the update and starting the installed version.",
                    (int)response.StatusCode,
                    response.ReasonPhrase);
                StartMainApplication(mainFile, args);
                return;
            }

            var apiResponse = await response.Content.ReadAsStringAsync();
            apiResponseJson = JsonSerializer.Deserialize<Api>(apiResponse);
        }
        catch (Exception e) {
            Console.WriteLine("Update check failed: {0}", e.Message);
            Console.WriteLine("Starting the installed version without updating.");
            StartMainApplication(mainFile, args);
            return;
        }

        var newExeUrl = apiResponseJson?.assets?.FirstOrDefault()?.browser_download_url;
        if (string.IsNullOrWhiteSpace(newExeUrl)) {
            Console.WriteLine("The GitHub release does not contain a downloadable application. Starting the installed version.");
            StartMainApplication(mainFile, args);
            return;
        }

        try {
            Console.WriteLine("Downloading the new application...");
            var newExeBytes = await httpClient.GetByteArrayAsync(newExeUrl);
            await File.WriteAllBytesAsync(tempFile, newExeBytes);
        }
        catch (Exception e) {
            Console.WriteLine("Unable to download the update: {0}", e.Message);
            Console.WriteLine("Starting the installed version without updating.");
            TryDelete(tempFile);
            StartMainApplication(mainFile, args);
            return;
        }

        if (!File.Exists(mainFile)) {
            Console.WriteLine("WindowsXSO.exe does not exist, so the update cannot be installed.");
            TryDelete(tempFile);
            return;
        }

        try {
            if (File.Exists(oldFile))
                File.Delete(oldFile);

            Console.WriteLine("Backing up the current application...");
            File.Copy(mainFile, oldFile);

            Console.WriteLine("Installing the update...");
            File.Move(tempFile, mainFile, true);
        }
        catch (Exception e) {
            Console.WriteLine("Unable to install the update: {0}", e.Message);
            if (!File.Exists(mainFile) && File.Exists(oldFile)) {
                try {
                    File.Copy(oldFile, mainFile);
                }
                catch (Exception restoreException) {
                    Console.WriteLine("Unable to restore the previous application: {0}", restoreException.Message);
                }
            }

            TryDelete(tempFile);
            StartMainApplication(mainFile, args);
            return;
        }

        TryDelete(oldFile);
        Console.WriteLine("Update installed successfully.");
        StartMainApplication(mainFile, args);
    }

    private static void StartMainApplication(string mainFile, string[]? args) {
        ResetUpdateFlag();

        if (!File.Exists(mainFile)) {
            Console.WriteLine("WindowsXSO.exe was not found. The application cannot be started.");
            return;
        }

        var useShellExecute = false;
        try {
            useShellExecute = Config.Configuration!.DeveloperVars.UseShellExecute;
        }
        catch {
            // Keep the default value if the configuration cannot be read.
        }

        try {
            var processInfo = new ProcessStartInfo {
                Arguments = string.Join(' ', args ?? Array.Empty<string>()),
                FileName = mainFile,
                WorkingDirectory = Environment.CurrentDirectory,
                UseShellExecute = useShellExecute,
                CreateNoWindow = false
            };

            if (Process.Start(processInfo) == null)
                Console.WriteLine("WindowsXSO.exe could not be started.");
        }
        catch (Exception e) {
            Console.WriteLine("Unable to start WindowsXSO.exe: {0}", e.Message);
        }
    }

    private static void ResetUpdateFlag() {
        try {
            Config.Configuration!.DeveloperVars.WasItUpdated = false;
            Config.Save();
        }
        catch {
            // Starting the installed application must not depend on saving this flag.
        }
    }

    private static void TryDelete(string path) {
        try {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch {
            // Temporary and backup files can be cleaned up manually if necessary.
        }
    }
}