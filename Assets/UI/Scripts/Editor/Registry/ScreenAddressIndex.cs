using System;
using System.Collections.Generic;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

namespace AngryKoala.UI
{
    internal sealed class ScreenAddressIndex
    {
        private readonly Dictionary<string, List<string>> _paths = new(StringComparer.Ordinal);

        public static ScreenAddressIndex Read(out bool retry)
        {
            retry = false;
            if (!AddressableAssetSettingsDefaultObject.SettingsExists)
            {
                return null;
            }

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                // An import can make the settings temporarily unavailable.
                retry = true;
                return null;
            }

            var index = new ScreenAddressIndex();
            var entries = new List<AddressableAssetEntry>();
            settings.GetAllAssets(entries, includeSubObjects: false);
            foreach (var entry in entries)
            {
                index.Add(entry.address, entry.AssetPath);
            }

            return index;
        }

        public void Add(string address, string path)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                return;
            }

            if (!_paths.TryGetValue(address, out var paths))
            {
                paths = new List<string>();
                _paths.Add(address, paths);
            }

            paths.Add(path);
        }

        public IReadOnlyList<string> Find(string address)
        {
            return _paths.TryGetValue(address, out var paths) ? paths : Array.Empty<string>();
        }
    }
}
