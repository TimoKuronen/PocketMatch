using UnityEngine;

namespace PocketMatch.Game.Effects
{
    public interface IEffectService
    {
        void PlayEffect(string effectKey, Vector3 position, Quaternion rotation = default, float scale = 1f);
    }
}
