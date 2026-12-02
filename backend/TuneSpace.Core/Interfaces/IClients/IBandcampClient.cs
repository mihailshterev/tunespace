using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IClients;

/// <summary>
/// Client for Bandcamp's discover feed, a good source of independent and lesser-known artists.
/// </summary>
public interface IBandcampClient
{
    /// <summary>
    /// Discovers artists releasing music in a genre, optionally from one country.
    /// </summary>
    /// <param name="genre">A genre tag, or null for all genres.</param>
    /// <param name="countryCode">ISO 3166-1 code, or null for worldwide.</param>
    /// <param name="sortBy">"new", "top" or "rand".</param>
    /// <param name="limit">Maximum number of results.</param>
    Task<List<BandcampArtistModel>> DiscoverArtistsAsync(string? genre, string? countryCode, string sortBy, int limit);
}
