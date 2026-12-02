namespace TuneSpace.Infrastructure.Options;

public class LastFmOptions
{
    public string ApiKey { get; set; } = null!;

    /// <summary>
    /// Last.fm is switched off by default. Since 1 December 2026 every Last.fm read method (artist info, similar
    /// artists, tags, tag charts, user top artists) requires the API key's owner to have a Last.fm Pro subscription,
    /// and fails with error 33 "Pro Required" otherwise. While off, the recommender skips Last.fm entirely: no similar
    /// artists, tag charts, listener counts, Last.fm account linking or verified AI suggestions. The integration is
    /// kept intact; set <c>LastFm:Enabled</c> to true with a Pro-backed (or exempted) key to bring it back.
    /// ListenBrainz is the planned open replacement.
    /// </summary>
    public bool Enabled { get; set; }
}
