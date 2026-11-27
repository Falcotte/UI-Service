using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AngryKoala.UI
{
    internal sealed class AddressablesScreenLoader : IScreenLoader
    {
        public Task<GameObject> InstantiateAsync(string address, Transform parent)
        {
            var completionSource = new TaskCompletionSource<GameObject>();
            AsyncOperationHandle<GameObject> handle = Addressables.InstantiateAsync(address, parent);

            handle.Completed += completedHandle =>
            {
                if (completedHandle.Status == AsyncOperationStatus.Succeeded)
                {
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
            if (instance != null)
            {
                Addressables.ReleaseInstance(instance);
            }
        }
    }
}
