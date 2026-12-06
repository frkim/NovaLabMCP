using System.Text.Json.Nodes;
using NovaLabMCP.Api;

namespace NovaLabMCP.Tests;

public sealed class SettingsStoreTests
{
    [Fact]
    public void Get_InitialSettings_UsesConfiguredAnonymousValueAndSystemTheme()
    {
        var store = new SettingsStore(false);

        Assert.Equal(new AppSettings(false, "system"), store.Get());
    }

    [Fact]
    public void TryUpdate_ValidPartialUpdates_PreservesOtherSettings()
    {
        var store = new SettingsStore(true);

        Assert.True(store.TryUpdate(JsonNode.Parse("""{"defaultTheme":"dark"}""")!.AsObject(), out var theme));
        Assert.Equal(new AppSettings(true, "dark"), theme);
        Assert.True(store.TryUpdate(JsonNode.Parse("""{"anonymousConnectionEnabled":false}""")!.AsObject(), out var updated));
        Assert.Equal(new AppSettings(false, "dark"), updated);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"defaultTheme":"Dark"}""")]
    [InlineData("""{"defaultTheme":null}""")]
    [InlineData("""{"anonymousConnectionEnabled":"false"}""")]
    [InlineData("""{"anonymousConnectionEnabled":false,"unknown":true}""")]
    public void TryUpdate_InvalidInput_LeavesAllSettingsUnchanged(string json)
    {
        var store = new SettingsStore(true);

        Assert.False(store.TryUpdate(JsonNode.Parse(json)!.AsObject(), out var settings));
        Assert.Equal(new AppSettings(true, "system"), settings);
        Assert.Equal(settings, store.Get());
    }
}
