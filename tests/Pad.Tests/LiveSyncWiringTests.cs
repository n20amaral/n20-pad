using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pad.Core;
using Pad.Web.Data;

namespace Pad.Tests;

public class LiveSyncWiringTests(PadFactory factory) : IClassFixture<PadFactory>
{
    [Fact]
    public void The_app_listens_for_pad_changes_from_other_replicas_in_the_background()
    {
        var changes = factory.Services.GetRequiredService<IPadChanges>();

        Assert.IsType<PostgresPadChanges>(changes);
        Assert.Contains(factory.Services.GetServices<IHostedService>(), s => ReferenceEquals(s, changes));
    }
}
