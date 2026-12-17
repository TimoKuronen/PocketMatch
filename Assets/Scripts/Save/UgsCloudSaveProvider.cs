using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Unity.Services.CloudSave;
using UnityEngine;
using PocketMatch.Backend;

namespace PocketMatch.Save
{
    /// <summary>
    /// Stores the player save as one JSON item in Unity Cloud Save. Players sign in anonymously, so the save
    /// follows the install, not a user account.
    /// </summary>
    public sealed class UgsCloudSaveProvider : ICloudSaveProvider
    {
        private const string SaveKey = "player_data";

        private readonly IUgsInitializer ugs;

        public UgsCloudSaveProvider(IUgsInitializer ugs)
        {
            this.ugs = ugs;
        }

        public bool IsEnabled => true;

        public async UniTask InitializeAsync()
        {
            if (!await ugs.EnsureSignedInAsync())
                throw new InvalidOperationException("Unity Gaming Services sign-in failed.");
        }

        public async UniTask UploadAsync(PlayerData data)
        {
            var item = new Dictionary<string, object> { [SaveKey] = JsonUtility.ToJson(data) };
            await CloudSaveService.Instance.Data.Player.SaveAsync(item);
        }

        public async UniTask<PlayerData> DownloadAsync()
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { SaveKey });
            if (!items.TryGetValue(SaveKey, out var item))
                return null;

            return JsonUtility.FromJson<PlayerData>(item.Value.GetAsString());
        }
    }
}
