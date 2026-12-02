namespace TuneSpace.Core.Exceptions;

/// <summary>
/// Last.fm refused the API key (e.g. the key owner has no Pro subscription), so Last.fm data is unavailable for now.
/// </summary>
public class LastFmUnavailableException(string message) : Exception(message);
