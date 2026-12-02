using TuneSpace.Core.Common;

namespace TuneSpace.Core.Models;

/// <summary>
/// How closely two locations match.
/// </summary>
public enum LocationMatch
{
    None = 0,
    Country = 1,
    City = 2
}

/// <summary>
/// A location split into city and country, with the country normalized to its English name and ISO code.
/// Accepts the formats the app sees in practice: "City, Country", "Country, City", "Country" or an ISO code.
/// </summary>
public sealed record ParsedLocation(string? City, string? Country, string? CountryCode)
{
    public static ParsedLocation Empty { get; } = new(null, null, null);

    public bool IsEmpty => City is null && Country is null;

    public static ParsedLocation Parse(string? location)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            return Empty;
        }

        var parts = location.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return Empty;
        }

        for (var i = parts.Length - 1; i >= 0; i--)
        {
            if (CountryCatalog.TryResolve(parts[i], out var name, out var code))
            {
                var city = parts.Where((_, index) => index != i).FirstOrDefault();
                return new ParsedLocation(city, name, code);
            }
        }

        // Unknown country: keep the text so exact comparisons still work.
        return parts.Length == 1
            ? new ParsedLocation(parts[0], null, null)
            : new ParsedLocation(parts[0], parts[^1], null);
    }

    public static ParsedLocation FromParts(string? city, string? country)
    {
        return Parse(string.Join(", ", new[] { city, country }.Where(part => !string.IsNullOrWhiteSpace(part))));
    }

    public LocationMatch MatchAgainst(ParsedLocation other)
    {
        if (IsEmpty || other.IsEmpty)
        {
            return LocationMatch.None;
        }

        var sameCountry = CountryCode is not null && other.CountryCode is not null
            ? string.Equals(CountryCode, other.CountryCode, StringComparison.OrdinalIgnoreCase)
            : Country is not null && string.Equals(Country, other.Country, StringComparison.OrdinalIgnoreCase);

        var sameCity = City is not null && string.Equals(City, other.City, StringComparison.OrdinalIgnoreCase);
        var countryConflicts = CountryCode is not null && other.CountryCode is not null && !sameCountry;

        if (sameCity && !countryConflicts)
        {
            return LocationMatch.City;
        }

        return sameCountry ? LocationMatch.Country : LocationMatch.None;
    }

    public override string ToString()
    {
        return string.Join(", ", new[] { City, Country }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }
}
