using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AngryKoala.UI
{
    internal sealed class AddressablesScreenLoader : IScreenLoader
    {
        private readonly Dictionary<GameObject, AsyncOperationHandle<GameObject>> _handlesByInstance = new();

        public Task<GameObject> InstantiateAsync(string address, Transform parent)
        {
            if (string.IsNullOrEmpty(address))
            {
                return Task.FromResult<GameObject>(null);
            }

            var completionSource = new TaskCompletionSource<GameObject>();
            AsyncOperationHandle<GameObject> handle = Addressables.InstantiateAsync(address, parent);

            handle.Completed += completedHandle =>
            {
                if (completedHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    _handlesByInstance[completedHandle.Result] = completedHandle;
                    completionSource.TrySetResult(completedHandle.Result);
                    return;
                }

                if (completedHandle.IsValid())
                {
                    Addressables.ReleaseInstance(completedHandle);
                }

                completionSource.TrySetResult(null);
            };

            return completionSource.Task;
        }

        public void Release(GameObject instance)
        {
            if (instance is null)
            {
                return;
            }

            if (!_handlesByInstance.Remove(instance, out var handle))
            {
                return;
            }

            if (handle.IsValid())
            {
                Addressables.ReleaseInstance(handle);
            }
        }
    }
}
