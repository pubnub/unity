using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Reads the live test keys. The process environment wins over the env file, which is LIVE_ENV_FILE or, by default,
    /// .env.local in the repository root. Nothing here logs a value.
    /// </summary>
    public static class Env {
        private static readonly string[] OpenNames = { "UNITY_PUBLISH_KEY", "UNITY_SUBSCRIBE_KEY" };

        private static readonly string[] PamNames =
        {
            "UNITY_PAM_PUBLISH_KEY",
            "UNITY_PAM_SUBSCRIBE_KEY",
            "UNITY_PAM_SECRET_KEY",
        };

        private static readonly string[] DataSyncNames =
        {
            "UNITY_DS_PUBLISH_KEY",
            "UNITY_DS_SUBSCRIBE_KEY",
            "UNITY_DS_SECRET_KEY",
        };

        private static readonly string[] KeyNames = OpenNames.Concat(PamNames).Concat(DataSyncNames).ToArray();

        private static readonly object loadLock = new object();
        private static IReadOnlyDictionary<string, string> fileValues;

        /// <summary>Returns the first non-empty value of a name: the process environment, then the env file.</summary>
        public static string Get(string name) {
            var fromProcess = System.Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrEmpty(fromProcess)) {
                return fromProcess;
            }

            return FileValues().TryGetValue(name, out var fromFile) && !string.IsNullOrEmpty(fromFile) ? fromFile : null;
        }

        /// <summary>True when every key name of the role has a value.</summary>
        public static bool HasRole(Role role) => MissingNames(role).Count == 0;

        /// <summary>Returns the keys of the role, or throws naming the missing variables (never their values).</summary>
        public static Keys KeysOf(Role role) {
            var missing = MissingNames(role);
            if (missing.Count > 0) {
                throw new InvalidOperationException(
                    "missing keys: the " + RoleName(role) + " keyset is not configured, set " + string.Join(", ", missing));
            }

            var names = RoleNames(role);
            return new Keys(Get(names[0]), Get(names[1]), names.Length > 2 ? Get(names[2]) : null);
        }

        /// <summary>One line for the log: each role as set, or as missing with the names of its variables. Never a value.</summary>
        public static string RoleReport() {
            var parts = new List<string>();
            foreach (var role in new[] { Role.Open, Role.Pam, Role.DataSync }) {
                var missing = MissingNames(role);
                parts.Add(missing.Count == 0
                    ? RoleName(role) + " set"
                    : RoleName(role) + " missing (" + string.Join(", ", missing) + ")");
            }

            return "roles: " + string.Join(", ", parts);
        }

        /// <summary>Every non-empty key value, longest first, for redaction.</summary>
        public static IReadOnlyList<string> SecretValues() {
            return KeyNames
                .Select(Get)
                .Where(value => !string.IsNullOrEmpty(value))
                .Distinct(StringComparer.Ordinal)
                .OrderByDescending(value => value.Length)
                .ToList();
        }

        /// <summary>Reads a switch. off, 0, false and no mean false. on, 1, true and yes mean true. Unset or unknown means the default.</summary>
        public static bool Switch(string name, bool defaultValue) {
            var value = Get(name);
            if (string.IsNullOrEmpty(value)) {
                return defaultValue;
            }

            switch (value.Trim().ToLowerInvariant()) {
                case "off":
                case "0":
                case "false":
                case "no":
                    return false;
                case "on":
                case "1":
                case "true":
                case "yes":
                    return true;
                default:
                    return defaultValue;
            }
        }

        private static string[] RoleNames(Role role) {
            switch (role) {
                case Role.Open:
                    return OpenNames;
                case Role.Pam:
                    return PamNames;
                case Role.DataSync:
                    return DataSyncNames;
                default:
                    throw new ArgumentOutOfRangeException(nameof(role));
            }
        }

        private static string RoleName(Role role) => role.ToString().ToLowerInvariant();

        private static List<string> MissingNames(Role role) =>
            RoleNames(role).Where(name => string.IsNullOrEmpty(Get(name))).ToList();

        private static IReadOnlyDictionary<string, string> FileValues() {
            lock (loadLock) {
                fileValues ??= ReadEnvFile(EnvFilePath());
                return fileValues;
            }
        }

        private static string EnvFilePath() {
            var configured = System.Environment.GetEnvironmentVariable("LIVE_ENV_FILE");
            if (!string.IsNullOrWhiteSpace(configured)) {
                return configured.Trim();
            }

            return Path.Combine(RepositoryRoot(), ".env.local");
        }

        /// <summary>The repository root: the folder above PubNubUnity, which holds the Unity project's Assets folder.</summary>
        private static string RepositoryRoot() {
            return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", ".."));
        }

        private static IReadOnlyDictionary<string, string> ReadEnvFile(string path) {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) {
                return values;
            }

            foreach (var raw in File.ReadAllLines(path)) {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) {
                    continue;
                }

                var separator = line.IndexOf('=');
                if (separator <= 0) {
                    continue;
                }

                var name = line.Substring(0, separator).Trim();
                values[name] = Unquote(line.Substring(separator + 1).Trim());
            }

            return values;
        }

        private static string Unquote(string value) {
            if (value.Length >= 2
                && (value[0] == '"' || value[0] == '\'')
                && value[value.Length - 1] == value[0]) {
                return value.Substring(1, value.Length - 2);
            }

            return value;
        }
    }
}
