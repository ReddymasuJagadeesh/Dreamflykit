using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Dreamflykit.Infrastructure.Persistence;

/// <summary>
/// Resolves and normalizes PostgreSQL connection strings from standard .NET configuration keys
/// (e.g. <c>ConnectionStrings__DefaultConnection</c>) or cloud PaaS environment variables
/// (<c>DATABASE_URL</c>, <c>POSTGRES_URL</c>), supporting both ADO.NET key-value strings and
/// Render/Heroku <c>postgres://</c> / <c>postgresql://</c> URIs.
/// </summary>
public static class PostgresConnectionStringResolver
{
    private static readonly string[] FallbackConfigKeys =
    [
        "DATABASE_URL",
        "POSTGRES_URL",
        "POSTGRESQL_URL"
    ];

    public sealed record ResolvedConnection(
        string ConnectionString,
        string SourceKey,
        string Host,
        int Port,
        string Database,
        SslMode SslMode);

    /// <summary>
    /// Resolves and validates the PostgreSQL connection string from configuration.
    /// Throws <see cref="InvalidOperationException"/> if missing or malformed.
    /// </summary>
    public static ResolvedConnection Resolve(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var (rawValue, sourceKey) = FindRawConnectionString(configuration);
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            throw new InvalidOperationException(
                "PostgreSQL connection string was not found. Configure 'ConnectionStrings:DefaultConnection' " +
                "(environment variable 'ConnectionStrings__DefaultConnection') or 'DATABASE_URL'.");
        }

        return Normalize(rawValue, sourceKey);
    }

    /// <summary>
    /// Resolves from configuration if present, otherwise normalizes the provided fallback string (for design-time tools).
    /// </summary>
    public static ResolvedConnection ResolveOrFallback(IConfiguration configuration, string fallbackConnectionString)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var (rawValue, sourceKey) = FindRawConnectionString(configuration);
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return Normalize(fallbackConnectionString, "DesignTimeFallback");
        }

        return Normalize(rawValue, sourceKey);
    }

    /// <summary>
    /// Normalizes either a <c>postgres://</c> / <c>postgresql://</c> URI or an ADO.NET key-value connection string
    /// into a validated Npgsql connection string with appropriate cloud SSL and pooling defaults.
    /// </summary>
    public static ResolvedConnection Normalize(string rawConnectionString, string sourceKey = "ConnectionStrings:DefaultConnection")
    {
        var cleaned = TrimSurroundingQuotes(rawConnectionString);
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            throw new InvalidOperationException(
                $"PostgreSQL connection string from '{sourceKey}' is empty.");
        }

        NpgsqlConnectionStringBuilder builder;
        bool sslExplicitlyConfigured;

        if (IsPostgresUri(cleaned))
        {
            (builder, sslExplicitlyConfigured) = ParseFromUri(cleaned, sourceKey);
        }
        else
        {
            (builder, sslExplicitlyConfigured) = ParseFromKeyValue(cleaned, sourceKey);
        }

        if (string.IsNullOrWhiteSpace(builder.Host))
        {
            throw new InvalidOperationException(
                $"PostgreSQL connection string from '{sourceKey}' is missing a valid Host.");
        }

        if (string.IsNullOrWhiteSpace(builder.Database))
        {
            throw new InvalidOperationException(
                $"PostgreSQL connection string from '{sourceKey}' is missing a Database name.");
        }

        if (string.IsNullOrWhiteSpace(builder.Username))
        {
            throw new InvalidOperationException(
                $"PostgreSQL connection string from '{sourceKey}' is missing a Username.");
        }

        if (builder.Port <= 0)
        {
            builder.Port = 5432;
        }

        if (!sslExplicitlyConfigured)
        {
            builder.SslMode = RequiresTlsByDefault(builder.Host)
                ? SslMode.Require
                : SslMode.Prefer;
        }

        if (!HasKeyword(cleaned, "Pooling"))
        {
            builder.Pooling = true;
        }

        if (!HasKeyword(cleaned, "Timeout") && !HasKeyword(cleaned, "connect_timeout"))
        {
            builder.Timeout = 30;
        }

        return new ResolvedConnection(
            ConnectionString: builder.ConnectionString,
            SourceKey: sourceKey,
            Host: builder.Host,
            Port: builder.Port,
            Database: builder.Database,
            SslMode: builder.SslMode);
    }

    /// <summary>
    /// Returns a safe diagnostic summary without exposing credentials.
    /// </summary>
    public static string ToRedactedSummary(ResolvedConnection resolved) =>
        $"Source={resolved.SourceKey}; Host={resolved.Host}; Port={resolved.Port}; Database={resolved.Database}; SslMode={resolved.SslMode}";

    private static (string? Value, string SourceKey) FindRawConnectionString(IConfiguration configuration)
    {
        var primary = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(primary))
        {
            return (primary, "ConnectionStrings:DefaultConnection");
        }

        foreach (var key in FallbackConfigKeys)
        {
            var candidate = configuration[key];
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return (candidate, key);
            }
        }

        return (null, "ConnectionStrings:DefaultConnection");
    }

    private static string TrimSurroundingQuotes(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var trimmed = input.Trim();
        if (trimmed.Length >= 2 &&
            ((trimmed.StartsWith('"') && trimmed.EndsWith('"')) ||
             (trimmed.StartsWith('\'') && trimmed.EndsWith('\''))))
        {
            trimmed = trimmed[1..^1].Trim();
        }

        return trimmed;
    }

    private static bool IsPostgresUri(string value) =>
        value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
        value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

    private static (NpgsqlConnectionStringBuilder Builder, bool SslExplicitlyConfigured) ParseFromUri(string uriText, string sourceKey)
    {
        if (!Uri.TryCreate(uriText, UriKind.Absolute, out var uri) ||
            (!string.Equals(uri.Scheme, "postgres", StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(uri.Scheme, "postgresql", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"PostgreSQL URI in '{sourceKey}' could not be parsed. Ensure special characters in credentials are properly formatted.");
        }

        var database = uri.AbsolutePath.Trim('/');
        if (string.IsNullOrWhiteSpace(database))
        {
            throw new InvalidOperationException(
                $"PostgreSQL URI in '{sourceKey}' is missing the database name in the path (expected postgresql://user:pass@host/database).");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(database)
        };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var separatorIndex = uri.UserInfo.IndexOf(':');
            if (separatorIndex >= 0)
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo[..separatorIndex]);
                builder.Password = Uri.UnescapeDataString(uri.UserInfo[(separatorIndex + 1)..]);
            }
            else
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo);
            }
        }

        var sslExplicit = false;
        if (!string.IsNullOrEmpty(uri.Query))
        {
            var pairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var pair in pairs)
            {
                var eqIndex = pair.IndexOf('=');
                if (eqIndex <= 0)
                {
                    continue;
                }

                var rawKey = Uri.UnescapeDataString(pair[..eqIndex]).Trim();
                var rawVal = Uri.UnescapeDataString(pair[(eqIndex + 1)..]).Trim();

                if (string.Equals(rawKey, "sslmode", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(rawKey, "ssl mode", StringComparison.OrdinalIgnoreCase))
                {
                    if (TryParseSslMode(rawVal, out var sslMode))
                    {
                        builder.SslMode = sslMode;
                        sslExplicit = true;
                    }
                }
                else if (string.Equals(rawKey, "pooling", StringComparison.OrdinalIgnoreCase) &&
                         bool.TryParse(rawVal, out var pooling))
                {
                    builder.Pooling = pooling;
                }
                else if ((string.Equals(rawKey, "timeout", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(rawKey, "connect_timeout", StringComparison.OrdinalIgnoreCase)) &&
                         int.TryParse(rawVal, out var timeoutSeconds) && timeoutSeconds > 0)
                {
                    builder.Timeout = timeoutSeconds;
                }
                else if (string.Equals(rawKey, "application_name", StringComparison.OrdinalIgnoreCase))
                {
                    builder.ApplicationName = rawVal;
                }
            }
        }

        return (builder, sslExplicit);
    }

    private static (NpgsqlConnectionStringBuilder Builder, bool SslExplicitlyConfigured) ParseFromKeyValue(string rawKeyValue, string sourceKey)
    {
        try
        {
            NpgsqlConnectionStringBuilder builder;
            try
            {
                builder = new NpgsqlConnectionStringBuilder(rawKeyValue);
            }
            catch (ArgumentException) when (HasKeyword(rawKeyValue, "TrustServerCertificate") || HasKeyword(rawKeyValue, "Trust Server Certificate"))
            {
                // Strip legacy Npgsql < 8 TrustServerCertificate keyword if Npgsql 8 rejects it
                var sanitized = StripUnsupportedLegacyKeywords(rawKeyValue);
                builder = new NpgsqlConnectionStringBuilder(sanitized);
            }

            var sslExplicit = HasKeyword(rawKeyValue, "SslMode") ||
                              HasKeyword(rawKeyValue, "SSL Mode");

            return (builder, sslExplicit);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"PostgreSQL connection string in '{sourceKey}' is invalid: {ex.Message}",
                ex);
        }
    }

    private static string StripUnsupportedLegacyKeywords(string connectionString)
    {
        var segments = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries);
        var kept = new List<string>(segments.Length);

        foreach (var segment in segments)
        {
            var eqIdx = segment.IndexOf('=');
            if (eqIdx > 0)
            {
                var key = segment[..eqIdx].Trim();
                if (string.Equals(key, "TrustServerCertificate", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(key, "Trust Server Certificate", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }
            kept.Add(segment.Trim());
        }

        return string.Join(';', kept);
    }

    private static bool TryParseSslMode(string value, out SslMode sslMode)
    {
        var normalized = value.Trim().Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
        if (Enum.TryParse<SslMode>(normalized, ignoreCase: true, out sslMode))
        {
            return true;
        }

        sslMode = SslMode.Prefer;
        return false;
    }

    private static bool RequiresTlsByDefault(string host)
    {
        var normalized = host.Trim().ToLowerInvariant();
        return normalized.EndsWith(".render.com", StringComparison.Ordinal) ||
               normalized.EndsWith(".oregon-postgres.render.com", StringComparison.Ordinal) ||
               normalized.EndsWith(".frankfurt-postgres.render.com", StringComparison.Ordinal) ||
               normalized.EndsWith(".singapore-postgres.render.com", StringComparison.Ordinal) ||
               normalized.EndsWith(".ohio-postgres.render.com", StringComparison.Ordinal) ||
               normalized.EndsWith(".virginia-postgres.render.com", StringComparison.Ordinal) ||
               normalized.EndsWith(".neon.tech", StringComparison.Ordinal) ||
               normalized.EndsWith(".supabase.co", StringComparison.Ordinal) ||
               normalized.EndsWith(".rds.amazonaws.com", StringComparison.Ordinal) ||
               normalized.EndsWith(".postgres.database.azure.com", StringComparison.Ordinal);
    }

    private static bool HasKeyword(string raw, string keyword) =>
        raw.Contains(keyword + "=", StringComparison.OrdinalIgnoreCase) ||
        raw.Contains(keyword + " =", StringComparison.OrdinalIgnoreCase);
}
