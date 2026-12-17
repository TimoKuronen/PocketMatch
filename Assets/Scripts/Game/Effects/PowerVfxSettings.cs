using UnityEngine;

namespace PocketMatch.Game.Effects
{
    [CreateAssetMenu(fileName = "PowerVfxSettings", menuName = "ScriptableObjects/PowerVfxSettings", order = 2)]
    public class PowerVfxSettings : ScriptableObject
    {
        [Tooltip("Total time for the stagger wave to cover all affected tiles of a rainbow clear.")]
        public float spreadDuration = 0.5f;

        [Tooltip("Per-tile shrink duration after each mini burst of a rainbow clear starts.")]
        public float destroyDuration = 0.4f;

        [Tooltip("Total time for the stagger wave to cover a row or column clear.")]
        public float lineSpreadDuration = 0.25f;

        [Tooltip("Per-tile shrink duration after each mini burst of a row or column clear starts.")]
        public float lineDestroyDuration = 0.2f;

        [Tooltip("Minimum scale applied to each mini explosion instance.")]
        public float scaleJitterMin = 0.85f;

        [Tooltip("Maximum scale applied to each mini explosion instance.")]
        public float scaleJitterMax = 1.0f;
    }
}
