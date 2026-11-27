using System.Threading.Tasks;
using UnityEngine;

namespace AngryKoala.UI
{
    internal interface IScreenLoader
    {
        Task<GameObject> InstantiateAsync(string address, Transform parent);

        void Release(GameObject instance);
    }
}
