using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace TuneSpace.Core.Common;

/// <summary>
/// Resolves country names, aliases and ISO 3166 codes to a canonical English name and two-letter code, and maps
/// countries to GeoNames IDs (used by the Bandcamp discover API). Sources disagree on formats: MusicBrainz returns
/// ISO codes ("BG"), Bandcamp "City, Country" strings and band profiles free text, so all of them go through here.
/// </summary>
public static class CountryCatalog
{
    private static readonly Dictionary<string, (string Name, string Code)> Lookup = BuildLookup();

    /// <summary>
    /// GeoNames country IDs by ISO code, for the Bandcamp discover location filter
    /// (source: https://download.geonames.org/export/dump/countryInfo.txt). Countries missing here have no
    /// local Bandcamp results, because an unknown ID makes Bandcamp search worldwide.
    /// </summary>
    private static readonly Dictionary<string, int> GeoNameIds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AL"] = 783754,
        ["AR"] = 3865483,
        ["AT"] = 2782113,
        ["AU"] = 2077456,
        ["BA"] = 3277605,
        ["BE"] = 2802361,
        ["BG"] = 732800,
        ["BR"] = 3469034,
        ["BY"] = 630336,
        ["CA"] = 6251999,
        ["CH"] = 2658434,
        ["CL"] = 3895114,
        ["CN"] = 1814991,
        ["CO"] = 3686110,
        ["CR"] = 3624060,
        ["CY"] = 146669,
        ["CZ"] = 3077311,
        ["DE"] = 2921044,
        ["DK"] = 2623032,
        ["EC"] = 3658394,
        ["EE"] = 453733,
        ["EG"] = 357994,
        ["ES"] = 2510769,
        ["FI"] = 660013,
        ["FR"] = 3017382,
        ["GB"] = 2635167,
        ["GR"] = 390903,
        ["HR"] = 3202326,
        ["HU"] = 719819,
        ["ID"] = 1643084,
        ["IE"] = 2963597,
        ["IL"] = 294640,
        ["IN"] = 1269750,
        ["IS"] = 2629691,
        ["IT"] = 3175395,
        ["JP"] = 1861060,
        ["KE"] = 192950,
        ["KR"] = 1835841,
        ["LT"] = 597427,
        ["LU"] = 2960313,
        ["LV"] = 458258,
        ["MA"] = 2542007,
        ["ME"] = 3194884,
        ["MK"] = 718075,
        ["MX"] = 3996063,
        ["MY"] = 1733045,
        ["NG"] = 2328926,
        ["NL"] = 2750405,
        ["NO"] = 3144096,
        ["NZ"] = 2186224,
        ["PE"] = 3932488,
        ["PH"] = 1694008,
        ["PL"] = 798544,
        ["PR"] = 4566966,
        ["PT"] = 2264397,
        ["RO"] = 798549,
        ["RS"] = 6290252,
        ["RU"] = 2017370,
        ["SE"] = 2661886,
        ["SG"] = 1880251,
        ["SI"] = 3190538,
        ["SK"] = 3057568,
        ["TH"] = 1605651,
        ["TR"] = 298795,
        ["TW"] = 1668284,
        ["UA"] = 690791,
        ["US"] = 6252001,
        ["UY"] = 3439705,
        ["VE"] = 3625428,
        ["VN"] = 1562822,
        ["ZA"] = 953987,
    };

    /// <summary>
    /// Resolves a country name, alias or ISO code to its canonical English name and ISO code.
    /// </summary>
    public static bool TryResolve(string? value, [NotNullWhen(true)] out string? name, [NotNullWhen(true)] out string? code)
    {
        name = null;
        code = null;

        if (string.IsNullOrWhiteSpace(value) || !Lookup.TryGetValue(value.Trim(), out var match))
        {
            return false;
        }

        (name, code) = match;
        return true;
    }

    /// <summary>
    /// Returns the GeoNames ID of a country, or 0 (worldwide) when unknown.
    /// </summary>
    public static int GetGeoNameId(string? countryCode)
    {
        return countryCode is not null && GeoNameIds.TryGetValue(countryCode, out var id) ? id : 0;
    }

    private static Dictionary<string, (string Name, string Code)> BuildLookup()
    {
        var lookup = new Dictionary<string, (string Name, string Code)>(StringComparer.OrdinalIgnoreCase);

        void Add(string key, string name, string code)
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                lookup.TryAdd(key.Trim(), (name, code));
            }
        }

        // ICU data is unavailable when the app runs with invariant globalization, so the fallback list below
        // still covers the most common countries.
        try
        {
            foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
            {
                RegionInfo region;
                try
                {
                    region = new RegionInfo(culture.Name);
                }
                catch (ArgumentException)
                {
                    continue;
                }

                if (region.TwoLetterISORegionName.Length != 2 || !region.TwoLetterISORegionName.All(char.IsAsciiLetter))
                {
                    continue;
                }

                Add(region.EnglishName, region.EnglishName, region.TwoLetterISORegionName);
                Add(region.TwoLetterISORegionName, region.EnglishName, region.TwoLetterISORegionName);
                Add(region.ThreeLetterISORegionName, region.EnglishName, region.TwoLetterISORegionName);
                Add(region.NativeName, region.EnglishName, region.TwoLetterISORegionName);
            }
        }
        catch (CultureNotFoundException)
        {
        }

        (string Name, string Code)[] fallback =
        [
            ("Argentina", "AR"), ("Australia", "AU"), ("Austria", "AT"), ("Belgium", "BE"), ("Brazil", "BR"),
            ("Bulgaria", "BG"), ("Canada", "CA"), ("Chile", "CL"), ("Czechia", "CZ"), ("Denmark", "DK"),
            ("Finland", "FI"), ("France", "FR"), ("Germany", "DE"), ("Greece", "GR"), ("Hungary", "HU"),
            ("Ireland", "IE"), ("Italy", "IT"), ("Japan", "JP"), ("Mexico", "MX"), ("Netherlands", "NL"),
            ("New Zealand", "NZ"), ("Norway", "NO"), ("Poland", "PL"), ("Portugal", "PT"), ("Romania", "RO"),
            ("Serbia", "RS"), ("Spain", "ES"), ("Sweden", "SE"), ("Switzerland", "CH"), ("Ukraine", "UA"),
            ("United Kingdom", "GB"), ("United States", "US"),
        ];

        foreach (var (name, code) in fallback)
        {
            Add(name, name, code);
            Add(code, name, code);
        }

        // Aliases people and APIs commonly use.
        var aliases = new Dictionary<string, string>
        {
            ["USA"] = "US",
            ["United States of America"] = "US",
            ["America"] = "US",
            ["UK"] = "GB",
            ["Great Britain"] = "GB",
            ["Britain"] = "GB",
            ["England"] = "GB",
            ["Scotland"] = "GB",
            ["Wales"] = "GB",
            ["Northern Ireland"] = "GB",
            ["Czech Republic"] = "CZ",
            ["Holland"] = "NL",
            ["The Netherlands"] = "NL",
            ["South Korea"] = "KR",
            ["Korea"] = "KR",
            ["Russia"] = "RU",
        };

        foreach (var (alias, code) in aliases)
        {
            if (lookup.TryGetValue(code, out var target))
            {
                Add(alias, target.Name, target.Code);
            }
        }

        return lookup;
    }
}
