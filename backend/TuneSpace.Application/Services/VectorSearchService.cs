using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services;

internal class VectorSearchService(
    IArtistEmbeddingRepository artistEmbeddingRepository,
    IRecommendationContextRepository recommendationContextRepository,
    IEmbeddingService embeddingService) : IVectorSearchService
{
    public const string RegisteredBandSource = "TuneSpace";

    private readonly IArtistEmbeddingRepository _artistEmbeddingRepository = artistEmbeddingRepository;
    private readonly IRecommendationContextRepository _recommendationContextRepository = recommendationContextRepository;
    private readonly IEmbeddingService _embeddingService = embeddingService;

    async Task<List<BandModel>> IVectorSearchService.FindSimilarToProfileAsync(TasteProfile profile, int limit, CancellationToken cancellationToken)
    {
        var tasteEmbedding = await _embeddingService.EmbedTasteProfileAsync(profile, cancellationToken);
        if (tasteEmbedding is null)
        {
            return [];
        }

        await _recommendationContextRepository.CreateOrUpdateAsync(new RecommendationContext
        {
            UserId = profile.UserId,
            UserGenres = profile.TopGenres(20),
            UserLocation = profile.Location.ToString(),
            UserTopArtists = [.. profile.TopSeeds(20).Select(seed => seed.Name)],
            UserPreferenceEmbedding = tasteEmbedding,
            LastUpdated = DateTime.UtcNow
        });

        var nearest = await _artistEmbeddingRepository.FindNearestAsync(tasteEmbedding, _embeddingService.ModelName, limit);

        return [.. nearest.Select(result => ToBandModel(result.Artist, 1.0 - result.Distance))];
    }

    async Task IVectorSearchService.IndexArtistAsync(BandModel artist, string dataSource, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(artist.Name) || await _artistEmbeddingRepository.GetByArtistNameAsync(artist.Name) is not null)
        {
            return;
        }

        // Embedded later in batches by the background indexer (see EmbedMissingAsync), to keep requests fast.
        var genres = MusicTextNormalizer.NormalizeGenres(artist.Genres);

        await _artistEmbeddingRepository.CreateAsync(new ArtistEmbedding
        {
            ArtistName = artist.Name,
            BandcampUrl = artist.ExternalUrls.GetValueOrDefault("bandcamp"),
            Genres = genres,
            Location = string.IsNullOrWhiteSpace(artist.Location) ? null : artist.Location,
            Description = artist.Description,
            Followers = artist.Listeners > 0 ? artist.Listeners : null,
            ImageUrl = string.IsNullOrWhiteSpace(artist.ImageUrl) ? null : artist.ImageUrl,
            DataSource = dataSource
        });
    }

    async Task IVectorSearchService.IndexRegisteredBandAsync(Band band, CancellationToken cancellationToken)
    {
        var genres = MusicTextNormalizer.NormalizeGenres(band.Genre.Split(','));
        var location = ParsedLocation.FromParts(band.City, band.Country).ToString();
        var embedding = await _embeddingService.EmbedArtistAsync(
            new ArtistDocument(band.Name, genres, location, band.Description), cancellationToken);

        // Artist names are unique in the index, so a registered band takes over an external artist with its name.
        var existing = await _artistEmbeddingRepository.GetByBandIdAsync(band.Id)
            ?? await _artistEmbeddingRepository.GetByArtistNameAsync(band.Name);
        if (existing is null)
        {
            await _artistEmbeddingRepository.CreateAsync(new ArtistEmbedding
            {
                ArtistName = band.Name,
                BandId = band.Id,
                Genres = genres,
                Location = location,
                Description = band.Description,
                Embedding = embedding,
                EmbeddingModel = embedding is null ? null : _embeddingService.ModelName,
                DataSource = RegisteredBandSource
            });
            return;
        }

        existing.ArtistName = band.Name;
        existing.BandId = band.Id;
        existing.DataSource = RegisteredBandSource;
        existing.Genres = genres;
        existing.Location = location;
        existing.Description = band.Description;
        existing.Embedding = embedding;
        existing.EmbeddingModel = embedding is null ? null : _embeddingService.ModelName;
        existing.UpdatedAt = DateTime.UtcNow;
        await _artistEmbeddingRepository.SaveChangesAsync();
    }

    async Task<int> IVectorSearchService.EmbedMissingAsync(int batchSize, CancellationToken cancellationToken)
    {
        var artists = await _artistEmbeddingRepository.GetWithoutEmbeddingAsync(_embeddingService.ModelName, batchSize);
        if (artists.Count == 0)
        {
            return 0;
        }

        var embeddings = await _embeddingService.EmbedArtistsAsync(
            [.. artists.Select(a => new ArtistDocument(a.ArtistName, a.Genres, a.Location, a.Description))], cancellationToken);

        var embedded = 0;
        for (var i = 0; i < artists.Count; i++)
        {
            if (embeddings[i] is { } embedding)
            {
                artists[i].Embedding = embedding;
                artists[i].EmbeddingModel = _embeddingService.ModelName;
                artists[i].UpdatedAt = DateTime.UtcNow;
                embedded++;
            }
        }

        if (embedded > 0)
        {
            await _artistEmbeddingRepository.SaveChangesAsync();
        }

        return embedded;
    }

    private static BandModel ToBandModel(ArtistEmbedding artist, double similarity)
    {
        var isRegistered = artist.BandId.HasValue;
        var externalUrls = new Dictionary<string, string>();
        if (!string.IsNullOrEmpty(artist.BandcampUrl))
        {
            externalUrls["bandcamp"] = artist.BandcampUrl;
        }

        return new BandModel
        {
            Id = artist.BandId?.ToString(),
            Name = artist.ArtistName,
            Genres = [.. artist.Genres],
            Location = artist.Location ?? string.Empty,
            Description = artist.Description,
            ImageUrl = artist.ImageUrl ?? string.Empty,
            ExternalUrls = externalUrls,
            ExternalUrl = artist.BandcampUrl ?? string.Empty,
            Listeners = isRegistered ? 0 : artist.Followers ?? 0,
            IsRegistered = isRegistered,
            VectorSimilarity = Math.Clamp(similarity, 0, 1)
        };
    }
}
