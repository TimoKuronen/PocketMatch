using UnityEngine;

namespace PocketMatch.Game.Effects
{
    /// <summary>Marks the canvas that parents pooled effect objects, so <see cref="EffectService"/> receives it by injection.</summary>
    public class VfxCanvasRoot : MonoBehaviour
    {
        public Transform Root => transform;
    }
}
