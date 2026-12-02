using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Infrastructure.Clients;
using Xunit;

namespace TuneSpace.Tests.Unit.Clients;

public sealed class BandcampClientTests : IDisposable
{
    private readonly List<IDisposable> _disposables = [];

    /// <summary>Trimmed from a real discover_web response (December 2026): camelCase, no item tags.</summary>
    private const string DiscoverResponse = """
        {
          "results": [
            {
              "itemId": 2965938237, "itemType": "a", "title": "Celebration",
              "itemUrl": "https://peven.bandcamp.com/album/celebration?from=discover_page",
              "primaryImage": { "imageId": 447114926, "isArt": true },
              "bandId": 2694542515, "albumArtist": null, "bandName": "Peven",
              "bandUrl": "https://peven.bandcamp.com?from=discover_page",
              "price": { "amount": 1000, "currency": "EUR", "is_money": true },
              "bandGenreId": 12, "bandLocation": "Bulgaria",
              "bandImage": { "imageId": 48215894, "isArt": false }
            },
            {
              "itemId": 1, "itemType": "a", "title": "Second release",
              "bandId": 2694542515, "bandName": "Peven",
              "bandUrl": "https://peven.bandcamp.com?from=discover_page", "bandLocation": "Bulgaria"
            },
            {
              "itemId": 2, "itemType": "a", "title": "No art",
              "bandId": 3, "bandName": "Other Band", "bandUrl": "https://other.bandcamp.com", "bandLocation": "",
              "bandImage": { "imageId": 99, "isArt": false }
            }
          ],
          "resultCount": 3,
          "cursor": "abc"
        }
        """;

    [Fact]
    public async Task DiscoverArtistsAsync_ShouldReadCurrentResponseFormat()
    {
        var client = CreateClient(DiscoverResponse);

        var artists = await client.DiscoverArtistsAsync("post punk", "BG", "new", 10);

        Assert.Equal(["Peven", "Other Band"], artists.Select(a => a.Name));

        var peven = artists[0];
        Assert.Equal("Bulgaria", peven.Location);
        Assert.Equal("https://peven.bandcamp.com", peven.BandcampUrl);
        Assert.Equal("https://f4.bcbits.com/img/a447114926_10.jpg", peven.ImageUrl);
        Assert.Equal(["post-punk"], peven.Genres);

        var other = artists[1];
        Assert.Null(other.Location);
        Assert.Equal("https://f4.bcbits.com/img/99_10.jpg", other.ImageUrl);
    }

    [Fact]
    public async Task DiscoverArtistsAsync_ShouldReturnEmptyListWhenBandcampFails()
    {
        var client = CreateClient("not json", HttpStatusCode.OK);

        Assert.Empty(await client.DiscoverArtistsAsync("rock", null, "new", 10));
        Assert.Empty(await CreateClient("", HttpStatusCode.ServiceUnavailable).DiscoverArtistsAsync("rock", null, "new", 10));
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }

    private IBandcampClient CreateClient(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new StubHandler(() => new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
        _disposables.Add(handler);

        var httpClient = new HttpClient(handler, disposeHandler: false);
        _disposables.Add(httpClient);

        return new BandcampClient(httpClient, NullLogger<BandcampClient>.Instance);
    }

    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(respond());
        }
    }
}
