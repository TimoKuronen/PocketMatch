using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

namespace PocketMatch.Save
{
    public class CloudSaveBootstrap : MonoBehaviour
    {
        [Inject] private ISaveService saveService;

        private void Start()
        {
            saveService.InitializeCloudAsync().Forget();
        }
    }
}
