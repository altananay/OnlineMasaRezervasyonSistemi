namespace WebUI.Extensions
{
    /// <summary>
    /// Loads local development settings from the repository's <c>.env</c> file — the
    /// same file docker-compose reads, so the database password lives in exactly one
    /// place and there is nothing else to set up. <c>.env</c> is gitignored, so this
    /// keeps secrets out of source control without depending on a User Secrets store.
    /// Development only; production continues to use environment variables.
    /// </summary>
    public static class DotEnvExtensions
    {
        private const string DefaultHost = "localhost";
        private const string DefaultPort = "1433";
        private const string DefaultDatabase = "MasaRezervasyon";

        public static IConfigurationBuilder AddRepositoryDotEnv(
            this IConfigurationBuilder configuration,
            string contentRootPath)
        {
            string? path = FindDotEnv(contentRootPath);

            if (path is null)
            {
                return configuration;
            }

            Dictionary<string, string> values = Parse(File.ReadAllLines(path));
            var settings = new Dictionary<string, string?>();

            // Any KEY__SUB entry maps straight onto a configuration key, so anything
            // the app reads can be overridden from .env without changing this code.
            foreach ((string key, string value) in values)
            {
                if (key.Contains("__", StringComparison.Ordinal))
                {
                    settings[key.Replace("__", ":", StringComparison.Ordinal)] = value;
                }
            }

            AddIfMissing(settings, "Jwt:SigningKey", Lookup(values, "JWT_SIGNING_KEY"));
            AddIfMissing(settings, "Seed:AdminEmail", Lookup(values, "SEED_ADMIN_EMAIL"));
            AddIfMissing(settings, "Seed:AdminPassword", Lookup(values, "SEED_ADMIN_PASSWORD"));

            // The SA password is what docker-compose already needs; the rest of the
            // connection string is derived from it so there is nothing to keep in sync.
            string? saPassword = Lookup(values, "MSSQL_SA_PASSWORD");

            if (!string.IsNullOrWhiteSpace(saPassword))
            {
                string host = Lookup(values, "DB_HOST") ?? DefaultHost;
                string port = Lookup(values, "DB_PORT") ?? DefaultPort;
                string database = Lookup(values, "DB_NAME") ?? DefaultDatabase;

                AddIfMissing(
                    settings,
                    "ConnectionStrings:SqlServer",
                    $"Server={host},{port};Database={database};User Id=sa;Password={saPassword};"
                        + "TrustServerCertificate=True;Encrypt=True");
            }

            configuration.AddInMemoryCollection(settings);

            // Re-applied last so a real environment variable still wins over .env.
            configuration.AddEnvironmentVariables();

            return configuration;
        }

        /// <summary>
        /// Walks up from the content root looking for <c>.env</c>. The web project runs
        /// with its own folder as the content root, but the file sits at the repo root.
        /// </summary>
        private static string? FindDotEnv(string contentRootPath)
        {
            DirectoryInfo? directory = new(contentRootPath);

            for (int depth = 0; depth < 5 && directory is not null; depth++)
            {
                string candidate = Path.Combine(directory.FullName, ".env");

                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }

            return null;
        }

        private static Dictionary<string, string> Parse(IEnumerable<string> lines)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (string raw in lines)
            {
                string line = raw.Trim();

                if (line.Length == 0 || line.StartsWith('#'))
                {
                    continue;
                }

                int separator = line.IndexOf('=');

                if (separator <= 0)
                {
                    continue;
                }

                string key = line[..separator].Trim();
                string value = line[(separator + 1)..].Trim().Trim('"', '\'');

                if (key.Length > 0)
                {
                    values[key] = value;
                }
            }

            return values;
        }

        private static string? Lookup(Dictionary<string, string> values, string key)
        {
            return values.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value)
                ? value
                : null;
        }

        private static void AddIfMissing(Dictionary<string, string?> settings, string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value) && !settings.ContainsKey(key))
            {
                settings[key] = value;
            }
        }
    }
}
