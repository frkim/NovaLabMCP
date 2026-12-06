using System.Text.Json.Nodes;

namespace NovaLabMCP.Api;

public sealed record AppSettings(bool AnonymousConnectionEnabled, string DefaultTheme);

public sealed class SettingsStore(bool anonymousConnectionEnabled)
{
    private readonly object _sync = new();
    private AppSettings _settings = new(anonymousConnectionEnabled, "system");

    public AppSettings Get()
    {
        lock (_sync)
        {
            return _settings;
        }
    }

    public bool TryUpdate(JsonObject update, out AppSettings settings)
    {
        lock (_sync)
        {
            var anonymous = _settings.AnonymousConnectionEnabled;
            var theme = _settings.DefaultTheme;
            if (update.Count == 0)
            {
                settings = _settings;
                return false;
            }

            foreach (var (key, value) in update)
            {
                if (key == "anonymousConnectionEnabled" && value is JsonValue anonymousValue &&
                    anonymousValue.TryGetValue<bool>(out var parsedAnonymous))
                {
                    anonymous = parsedAnonymous;
                }
                else if (key == "defaultTheme" && value is JsonValue themeValue &&
                    themeValue.TryGetValue<string>(out var parsedTheme) &&
                    parsedTheme is "light" or "dark" or "system")
                {
                    theme = parsedTheme;
                }
                else
                {
                    settings = _settings;
                    return false;
                }
            }

            settings = _settings = new AppSettings(anonymous, theme);
            return true;
        }
    }
}
