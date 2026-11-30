using OpenCRM.Admin.App;

namespace OpenCRM.Admin.App.Tests.Unit;

public sealed class ActivityNavigationSettingsTests
{
    [Theory]
    [InlineData("{}", false)]
    [InlineData("{\"AdminDesktop\":{\"ShowUserActivity\":false}}", false)]
    [InlineData("{\"AdminDesktop\":{\"ShowUserActivity\":true}}", true)]
    public void ProductMustExplicitlyEnableActivityNavigation(string json, bool expected)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, json);
            Assert.Equal(expected, DesktopSettings.LoadUserActivityNavigationEnabled(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
