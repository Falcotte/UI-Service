using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AngryKoala.UI
{
    public static class ScreenRegistryValidator
    {
        /// <summary>
        /// Checks the current project settings and prefab assets without instantiating screens.
        /// Rows are numbered from one. An empty list means no issues were found.
        /// </summary>
        public static IReadOnlyList<ScreenRegistryIssue> Validate(ScreenRegistry registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            return Validate(registry, ScreenAddressIndex.Read(out _));
        }

        internal static IReadOnlyList<ScreenRegistryIssue> Validate(ScreenRegistry registry, ScreenAddressIndex addresses)
        {
            var issues = new List<ScreenRegistryIssue>();
            var registrations = registry.GetRegistrations();
            var seenKeys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < registrations.Count; i++)
            {
                var registration = registrations[i];
                int row = i + 1;
                if (string.IsNullOrWhiteSpace(registration.Key))
                {
                    issues.Add(new ScreenRegistryIssue(ScreenRegistryIssueCode.BlankKey, row, registration,
                        "Enter a key. This row is ignored at runtime.", severity: MessageType.Warning));
                    continue;
                }

                if (IsPadded(registration.Key))
                {
                    issues.Add(new ScreenRegistryIssue(ScreenRegistryIssueCode.PaddedKey, row, registration,
                        "Remove leading or trailing whitespace.", severity: MessageType.Warning));
                }

                if (!seenKeys.Add(registration.Key))
                {
                    issues.Add(new ScreenRegistryIssue(ScreenRegistryIssueCode.DuplicateKey, row, registration,
                        "Use a unique key. The first registration wins.", severity: MessageType.Warning));
                }

                var issue = CheckAddress(registration, row, addresses);
                if (issue != null)
                {
                    issues.Add(issue);
                }
            }

            return issues;
        }

        private static ScreenRegistryIssue CheckAddress(ScreenRegistration registration, int row,
            ScreenAddressIndex addresses)
        {
            if (string.IsNullOrWhiteSpace(registration.Address))
            {
                return new ScreenRegistryIssue(ScreenRegistryIssueCode.BlankAddress, row, registration,
                    "Supply the address of a screen prefab.");
            }

            if (addresses == null)
            {
                return new ScreenRegistryIssue(ScreenRegistryIssueCode.MissingSettings, row, registration,
                    "Addressables settings are unavailable. Create the settings or retry after import.");
            }

            var paths = addresses.Find(registration.Address);
            if (paths.Count == 0)
            {
                return new ScreenRegistryIssue(ScreenRegistryIssueCode.UnknownAddress, row, registration,
                    "No Addressables entry has this address. Check the spelling and register the screen prefab.");
            }

            if (paths.Count > 1)
            {
                return new ScreenRegistryIssue(ScreenRegistryIssueCode.AmbiguousAddress, row, registration,
                    $"Use a unique address. Found {paths.Count} entries ({string.Join(", ", paths)}).");
            }

            string path = paths[0];
            if (string.IsNullOrEmpty(path) || AssetDatabase.GetMainAssetTypeAtPath(path) == null)
            {
                return new ScreenRegistryIssue(ScreenRegistryIssueCode.MissingAsset, row, registration,
                    "The Addressables entry has no asset. Restore it or update the entry.", path);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                return new ScreenRegistryIssue(ScreenRegistryIssueCode.NotPrefab, row, registration,
                    $"'{path}' is not a prefab. Assign a screen prefab.", path);
            }

            if (prefab.GetComponentInChildren<UIScreen>(true) == null)
            {
                return new ScreenRegistryIssue(ScreenRegistryIssueCode.MissingScreen, row, registration,
                    $"Add a UIScreen to the root or a child of '{path}'.", path);
            }

            return null;
        }

        private static bool IsPadded(string key) =>
            char.IsWhiteSpace(key[0]) || char.IsWhiteSpace(key[key.Length - 1]);

        internal static void GetBlankKeyRows(IReadOnlyList<ScreenRegistration> registrations, List<int> results)
        {
            if (registrations == null)
            {
                throw new ArgumentNullException(nameof(registrations));
            }

            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();
            for (int i = 0; i < registrations.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(registrations[i].Key))
                {
                    results.Add(i);
                }
            }
        }

        internal static void GetPaddedKeys(IReadOnlyList<ScreenRegistration> registrations, List<string> results)
        {
            CollectKeys(registrations, results, registration => IsPadded(registration.Key));
        }

        internal static void GetDuplicateKeys(IReadOnlyList<ScreenRegistration> registrations, List<string> results)
        {
            var seenKeys = new HashSet<string>(StringComparer.Ordinal);
            CollectKeys(registrations, results, registration => !seenKeys.Add(registration.Key));
        }

        internal static void GetKeysWithBlankAddress(IReadOnlyList<ScreenRegistration> registrations, List<string> results)
        {
            CollectKeys(registrations, results, registration => string.IsNullOrWhiteSpace(registration.Address));
        }

        internal static void GetKeysWithUnknownAddress(IReadOnlyList<ScreenRegistration> registrations,
            ISet<string> knownAddresses, List<string> results)
        {
            if (knownAddresses == null)
            {
                throw new ArgumentNullException(nameof(knownAddresses));
            }

            CollectKeys(registrations, results, registration =>
                !string.IsNullOrWhiteSpace(registration.Address) && !knownAddresses.Contains(registration.Address));
        }

        private static void CollectKeys(IReadOnlyList<ScreenRegistration> registrations, List<string> results,
            Predicate<ScreenRegistration> matches)
        {
            if (registrations == null)
            {
                throw new ArgumentNullException(nameof(registrations));
            }

            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();
            var reported = new HashSet<string>(StringComparer.Ordinal);
            foreach (var registration in registrations)
            {
                if (!string.IsNullOrWhiteSpace(registration.Key) && matches.Invoke(registration) &&
                    reported.Add(registration.Key))
                {
                    results.Add(registration.Key);
                }
            }
        }
    }
}
