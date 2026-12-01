namespace TuneSpace.AppHost;

/// <summary>
/// The pgvector image, pinned by digest. The data volume is mounted at <c>/var/lib/postgresql</c>, where
/// PostgreSQL 18 images keep their versioned data directory.
/// </summary>
public static class PostgresConfig
{
    public const string Image = "pgvector/pgvector";
    public const string Tag = "pg18-trixie";
    public const string Digest = "5895949dfcdf308eb0cd31c950c93c14895c77f33fbedfecf1fa511ab1d4bcd2";
    public const string DatabaseName = "tunespace";
    public const string DataPath = "/var/lib/postgresql";
}
