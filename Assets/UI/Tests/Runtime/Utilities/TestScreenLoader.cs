using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AngryKoala.UI.Tests
{
    internal sealed class TestScreenLoader : IScreenLoader
    {
        private readonly Dictionary<string, GameObject> _templatesByAddress = new(StringComparer.Ordinal);
        private readonly HashSet<string> _failedAddresses = new(StringComparer.Ordinal);
        private readonly List<HeldLoad> _heldLoads = new();

        public int InstantiateCount { get; private set; }
        public int ReleaseCount { get; private set; }

        public bool HoldLoads { get; set; }

        public List<GameObject> LiveInstances { get; } = new();

        public void AddTemplate(string address, GameObject template)
        {
            _templatesByAddress[address] = template;
        }

        public void FailAddress(string address)
        {
            _failedAddresses.Add(address);
        }

        public void ClearFailure(string address)
        {
            _failedAddresses.Remove(address);
        }

        public Task<GameObject> InstantiateAsync(string address, Transform parent)
        {
            if (!HoldLoads)
            {
                return Task.FromResult(InstantiateInternal(address, parent));
            }

            var heldLoad = new HeldLoad(address, parent);
            _heldLoads.Add(heldLoad);

            return heldLoad.CompletionSource.Task;
        }

        public void Release(GameObject instance)
        {
            if (instance is null)
            {
                return;
            }

            ReleaseCount++;
            LiveInstances.RemoveAll(liveInstance => ReferenceEquals(liveInstance, instance));

            if (instance != null)
            {
                Object.Destroy(instance);
            }
        }

        public void CompleteHeldLoads()
        {
            var heldLoads = _heldLoads.ToArray();
            _heldLoads.Clear();

            foreach (var heldLoad in heldLoads)
            {
                heldLoad.CompletionSource.SetResult(InstantiateInternal(heldLoad.Address, heldLoad.Parent));
            }
        }

        private GameObject InstantiateInternal(string address, Transform parent)
        {
            if (_failedAddresses.Contains(address) || !_templatesByAddress.TryGetValue(address, out var template))
            {
                return null;
            }

            var instance = Object.Instantiate(template, parent);

            InstantiateCount++;
            LiveInstances.Add(instance);

            return instance;
        }

        private sealed class HeldLoad
        {
            public string Address { get; }
            public Transform Parent { get; }
            public TaskCompletionSource<GameObject> CompletionSource { get; } = new();

            public HeldLoad(string address, Transform parent)
            {
                Address = address;
                Parent = parent;
            }
        }
    }
}
