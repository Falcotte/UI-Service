using System;
using System.Collections.Generic;

namespace AngryKoala.UI
{
    internal static class ScreenRegistryValidator
    {
        public static void GetBlankKeyRows(IReadOnlyList<ScreenRegistration> registrations, List<int> results)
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

        public static void GetPaddedKeys(IReadOnlyList<ScreenRegistration> registrations, List<string> results)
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
                var key = registrations[i].Key;
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                if (char.IsWhiteSpace(key[0]) || char.IsWhiteSpace(key[key.Length - 1]))
                {
                    AddOnce(results, key);
                }
            }
        }

        public static void GetDuplicateKeys(IReadOnlyList<ScreenRegistration> registrations, List<string> results)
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

            var seenKeys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < registrations.Count; i++)
            {
                var key = registrations[i].Key;
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                if (!seenKeys.Add(key))
                {
                    AddOnce(results, key);
                }
            }
        }

        public static void GetKeysWithBlankAddress(IReadOnlyList<ScreenRegistration> registrations,
            List<string> results)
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
                var registration = registrations[i];
                if (!string.IsNullOrWhiteSpace(registration.Key) && string.IsNullOrWhiteSpace(registration.Address))
                {
                    AddOnce(results, registration.Key);
                }
            }
        }

        public static void GetKeysWithUnknownAddress(IReadOnlyList<ScreenRegistration> registrations,
            ISet<string> knownAddresses, List<string> results)
        {
            if (registrations == null)
            {
                throw new ArgumentNullException(nameof(registrations));
            }

            if (knownAddresses == null)
            {
                throw new ArgumentNullException(nameof(knownAddresses));
            }

            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();

            for (int i = 0; i < registrations.Count; i++)
            {
                var registration = registrations[i];
                if (string.IsNullOrWhiteSpace(registration.Key) || string.IsNullOrWhiteSpace(registration.Address))
                {
                    continue;
                }

                if (!knownAddresses.Contains(registration.Address))
                {
                    AddOnce(results, registration.Key);
                }
            }
        }

        private static void AddOnce(List<string> results, string key)
        {
            for (int i = 0; i < results.Count; i++)
            {
                if (string.Equals(results[i], key, StringComparison.Ordinal))
                {
                    return;
                }
            }

            results.Add(key);
        }
    }
}
