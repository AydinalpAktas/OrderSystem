using Microsoft.Extensions.Configuration;
using Npgsql;

namespace OrderSystem.Data;

/// <summary>
/// Resolves Neon PostgreSQL connection strings from environment variables or .env.local/.env files
/// and converts PostgreSQL URIs into Npgsql connection strings.
/// </summary>
public static class NeonConnectionHelper
{
    private static int _envLoaded;

    /// <summary>
    /// Resolves the PostgreSQL connection string. Uses pooled <c>DATABASE_URL</c> for runtime traffic
    /// and direct <c>DATABASE_URL_UNPOOLED</c> when <paramref name="preferUnpooled"/> is true (e.g. EF migrations).
    /// </summary>
    public static string? ResolveConnectionString(IConfiguration? configuration, bool preferUnpooled = false)
    {
        LoadDotEnvIfPresent();

        var primaryVar = preferUnpooled ? "DATABASE_URL_UNPOOLED" : "DATABASE_URL";
        var fallbackVar = preferUnpooled ? "DATABASE_URL" : "DATABASE_URL_UNPOOLED";

        var envUrl = Environment.GetEnvironmentVariable(primaryVar);
        if (string.IsNullOrWhiteSpace(envUrl))
        {
            envUrl = Environment.GetEnvironmentVariable(fallbackVar);
        }

        if (!string.IsNullOrWhiteSpace(envUrl))
        {
            return ToNpgsqlConnectionString(envUrl);
        }

        return configuration?.GetConnectionString("Default");
    }

    /// <summary>
    /// Converts a <c>postgresql://</c> or <c>postgres://</c> URI into an Npgsql key-value connection string.
    /// Returns non-URI connection strings unchanged.
    /// </summary>
    public static string ToNpgsqlConnectionString(string value)
    {
        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        var uri = new Uri(value);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            SslMode = SslMode.Require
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

        if (!string.IsNullOrEmpty(uri.Query))
        {
            foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var eq = pair.IndexOf('=');
                if (eq <= 0) continue;

                var key = Uri.UnescapeDataString(pair[..eq]).ToLowerInvariant();
                var val = Uri.UnescapeDataString(pair[(eq + 1)..]).ToLowerInvariant();

                if (key == "sslmode")
                {
                    builder.SslMode = val switch
                    {
                        "disable" => SslMode.Disable,
                        "allow" => SslMode.Allow,
                        "prefer" => SslMode.Prefer,
                        "require" => SslMode.Require,
                        "verify-ca" => SslMode.VerifyCA,
                        "verify-full" => SslMode.VerifyFull,
                        _ => SslMode.Require
                    };
                }
            }
        }

        return builder.ConnectionString;
    }

    private static void LoadDotEnvIfPresent()
    {
        if (Interlocked.Exchange(ref _envLoaded, 1) == 1)
        {
            return;
        }

        // Load .env.local first, then .env; existing process env vars always win.
        foreach (var fileName in new[] { ".env.local", ".env" })
        {
            var path = FindFileUpwards(fileName);
            if (path is not null)
            {
                ApplyEnvFile(path);
            }
        }
    }

    private static string? FindFileUpwards(string fileName)
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var dir = new DirectoryInfo(start);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, fileName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
        }

        return null;
    }

    private static void ApplyEnvFile(string path)
    {
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
            {
                continue;
            }

            var eq = line.IndexOf('=');
            if (eq <= 0)
            {
                continue;
            }

            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim();
            if ((value.StartsWith('"') && value.EndsWith('"') && value.Length >= 2) ||
                (value.StartsWith('\'') && value.EndsWith('\'') && value.Length >= 2))
            {
                value = value[1..^1];
            }

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
