using System.Reflection;
using Tare.Http;
using Xunit;

namespace Tare.Core.Tests;

/// <summary>
/// What <c>Create</c> builds for real use cannot be reached through a stubbed handler, so
/// these read the transport back off the client it would hand out. Each fetcher walks its
/// redirect chain itself; a transport that also follows redirects makes that walk
/// unreachable, because the policy never sees a hop the transport already took.
/// </summary>
public class FetcherTransportTests
{
    private static SocketsHttpHandler? TransportOf(HttpClient client) =>
        typeof(HttpMessageInvoker)
            .GetField("_handler", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(client) as SocketsHttpHandler;

    [Fact]
    public void The_url_source_does_not_let_the_transport_follow_redirects()
    {
        var transport = TransportOf(HttpClaimSource.NewClient(null));

        Assert.NotNull(transport);
        Assert.False(transport.AllowAutoRedirect);
    }

    [Fact]
    public void The_verifiers_fetcher_does_not_let_the_transport_follow_redirects()
    {
        var transport = TransportOf(ClaudeClaimVerifier.NewFetcher(null));

        Assert.NotNull(transport);
        Assert.False(transport.AllowAutoRedirect);
    }

    [Fact]
    public void The_crossref_source_does_not_let_the_transport_follow_redirects()
    {
        var transport = TransportOf(CrossrefClaimSource.NewClient(null, CrossrefOptions.Default));

        Assert.NotNull(transport);
        Assert.False(transport.AllowAutoRedirect);
    }
}
