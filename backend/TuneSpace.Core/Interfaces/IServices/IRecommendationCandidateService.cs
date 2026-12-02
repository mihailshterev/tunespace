using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Gathers recommendation candidates from each source. Candidates carry their source and reasons; scoring happens later.
/// </summary>
public interface IRecommendationCandidateService
{
    /// <summary>Bands registered on TuneSpace that the user doesn't follow yet, with their next show.</summary>
    Task<List<BandModel>> GetRegisteredBandsAsync(TasteProfile profile, CancellationToken cancellationToken = default);

    /// <summary>Artists Last.fm considers similar to the user's strongest seed artists.</summary>
    Task<List<BandModel>> GetSimilarArtistsAsync(TasteProfile profile, CancellationToken cancellationToken = default);

    /// <summary>Active artists from the user's city or country (MusicBrainz and Bandcamp).</summary>
    Task<List<BandModel>> GetLocalSceneAsync(TasteProfile profile, CancellationToken cancellationToken = default);

    /// <summary>Lesser-known artists in the user's genres, from deeper Last.fm tag pages and Bandcamp's new releases.</summary>
    Task<List<BandModel>> GetUndergroundAsync(TasteProfile profile, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cover images of the registered bands among <paramref name="bands"/>, keyed by band ID. The bands themselves
    /// aren't changed, so cached results don't hold on to the images.
    /// </summary>
    Task<Dictionary<string, byte[]>> LoadCoverImagesAsync(IReadOnlyList<BandModel> bands, CancellationToken cancellationToken = default);
}
