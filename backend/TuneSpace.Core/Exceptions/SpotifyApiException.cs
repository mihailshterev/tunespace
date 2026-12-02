namespace TuneSpace.Core.Exceptions;

/// <summary>
/// A Spotify API call failed. <see cref="StatusCode"/> is Spotify's response status when there was one.
/// </summary>
public class SpotifyApiException(string message, System.Net.HttpStatusCode? statusCode = null) : Exception(message)
{
    public System.Net.HttpStatusCode? StatusCode { get; } = statusCode;
}
