using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IClients;

/// <summary>
/// Provides methods for interacting with the MusicBrainz API to retrieve music artist/band information.
/// </summary>
public interface IMusicBrainzClient
{
    /// <summary>
    /// Finds active artists from a city (or, failing that, its country), optionally limited to some genres.
    /// </summary>
    Task<List<BandModel>> GetActiveArtistsByLocationAsync(ParsedLocation location, IReadOnlyList<string> genres, int limit);
}
