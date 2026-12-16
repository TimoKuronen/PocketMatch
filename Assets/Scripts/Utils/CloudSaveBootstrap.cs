using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

public class CloudSaveBootstrap : MonoBehaviour
{
    [Inject] private ISaveService saveService;

    private void Start()
    {
        saveService.InitializeCloudAsync().Forget();
    }
}
