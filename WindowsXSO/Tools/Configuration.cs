using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog;

namespace WindowsXSO;

public class Configuration {
    [JsonPropertyName("Developer Variables (Please never change these values, unless told otherwise for debugging)")] public DeveloperVars DeveloperVars { get; init; } = new();
    [JsonPropertyName("Toggle Comment")] public string? ToggleComment { get; init; } = "True - Enable Whitelist (Only allow specified), False - Enable Blacklist (Block specified)";
    [JsonPropertyName("Enable Whitelist")] public bool EnableWhitelist { get; init; } = true;
    [JsonPropertyName("Target Application Names")] public List<string>? TargetApplicationNames { get; init; } = ["discord", "discord ptb", "discord canary"];
    [JsonPropertyName("Auto-Close with SteamVR")] public bool AutoCloseWithSteamVr { get; init; } = true;
    [JsonPropertyName("Auto Minimize Window")] public bool AutoMinimize { get; init; } = true;
    [JsonPropertyName("Auto Update")] public bool AutoUpdate { get; init; } = true;
    [JsonPropertyName("Language")] public LanguageConf Language { get; init; } = new();
    [JsonPropertyName("XSOverlay Settings")] public XsOverlaySettings XsOverlaySettings { get; init; } = new();
}

public class DeveloperVars {
    [JsonPropertyName("Config Version")] public int ConfigVersion { get; set; } = Vars.ConfigVersion;
    [JsonPropertyName("Was it updated?")] public bool WasItUpdated { get; set; } = false;
    [JsonPropertyName("Use Shell Execute")] public bool UseShellExecute { get; init; } = false;
}

public class LanguageConf {
    [JsonPropertyName("Comment")] public string? Comment { get; set; } = "0=English, 1=Espanol, 2=Deutsch";
    [JsonPropertyName("Set")] public int Language { get; init; } = 0;
}

public class XsOverlaySettings {
    [JsonPropertyName("Opacity Comment")] public string OpacityComment { get; set; } = "Opacity of the popup (0.0 - 1.0)";
    public float Opacity { get; set; } = 0.8f;
    [JsonPropertyName("Volume Comment")] public string VolumeComment { get; set; } = "Volume of the popup (0.0 - 1.0)";
    public float Volume { get; set; } = 0.2f;
    [JsonPropertyName("Notification Sound Comment")] public string NotificationSoundComment { get; set; } = "0=Default, 1=Warning, 2=Error";
    [JsonPropertyName("Sound")] public int NotificationSound { get; init; } = 0;
}

public static class Config {
    private static readonly ILogger Logger = Log.ForContext(typeof(Config));
    public static Configuration? Configuration { get; private set; }

    public static void Load() {
        var hasFile = File.Exists("Config.json");

        var defaultConfig = new Configuration {
            ToggleComment = "True - Enable Whitelist (Only allow specified), False - Enable Blacklist (Block specified)",
            EnableWhitelist = true,
            TargetApplicationNames = new List<string> { "discord", "discord ptb", "discord canary" },
            AutoCloseWithSteamVr = true,
            AutoUpdate = true,
            AutoMinimize = true,
            DeveloperVars = new DeveloperVars {
                ConfigVersion = Vars.ConfigVersion,
                WasItUpdated = false,
                UseShellExecute = false
            },
            Language = new LanguageConf {
                Comment = "0=English, 1=Espanol, 2=Deutsch",
                Language = 0
            },
            XsOverlaySettings = new XsOverlaySettings {
                OpacityComment = "Opacity of the popup (0.0 - 1.0)",
                Opacity = 0.8f,
                VolumeComment = "Volume of the popup (0.0 - 1.0)",
                Volume = 0.2f,
                NotificationSoundComment = "0=Default, 1=Warning, 2=Error",
                NotificationSound = 0
            }
        };

        bool update;
        Configuration? config = null;
        if (hasFile) {
            if (Vars.Verbose)
                Logger.Information("Config.json {0}found", hasFile ? "" : "not ");
            var oldJson = File.ReadAllText("Config.json");
            config = JsonSerializer.Deserialize<Configuration>(oldJson);
            if (config?.DeveloperVars.ConfigVersion == Vars.ConfigVersion) {
                if (Vars.Verbose)
                    Logger.Information("same config version");
                Configuration = config;
                update = false;
            }
            else {
                if (Vars.Verbose)
                    Logger.Information("different config version... loading new config");
                update = true;
                config!.DeveloperVars.ConfigVersion = Vars.ConfigVersion;
            }
        }
        else {
            update = true;
        }

        var json = JsonSerializer.Serialize(config ?? defaultConfig, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText("Config.json", json);
        Logger.Information("{0} Config.json", update ? "Updated" : hasFile ? "Loaded" : "Created");
        Configuration = config ?? defaultConfig;
    }

    public static void Save() {
        if (Vars.Verbose)
            Logger.Information("Saving Config.json");
        File.WriteAllText("Config.json", JsonSerializer.Serialize(Configuration, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static void CheckFloatValues() {
        if (Vars.Verbose)
            Logger.Information("Checking float values");
        if (Configuration!.XsOverlaySettings.Opacity > 1.0f) {
            Configuration.XsOverlaySettings.Opacity = 0.8f;
            Logger.Warning("Opacity value was greater than 1.0, setting to 0.8");
        }

        if (Configuration.XsOverlaySettings.Opacity < 0.0f) {
            Configuration.XsOverlaySettings.Opacity = 0.8f;
            Logger.Warning("Opacity value was less than 0.0, setting to 0.8");
        }

        if (Configuration.XsOverlaySettings.Volume > 1.0f) {
            Configuration.XsOverlaySettings.Volume = 0.2f;
            Logger.Warning("Volume value was greater than 1.0, setting to 0.2");
        }

        if (Configuration.XsOverlaySettings.Volume < 0.0f) {
            Configuration.XsOverlaySettings.Volume = 0.2f;
            Logger.Warning("Volume value was less than 0.0, setting to 0.2");
        }

        Save();
    }

    public static string GetSound() => Configuration!.XsOverlaySettings.NotificationSound switch {
        0 => "Default",
        1 => "Warning",
        2 => "Error",
        _ => "Default"
    };
}