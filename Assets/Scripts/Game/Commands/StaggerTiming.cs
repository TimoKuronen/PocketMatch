
namespace PocketMatch.Game.Commands
{
    /// <summary>Pacing of one staggered destroy.</summary>
    public readonly struct StaggerTiming
    {
        public float SpreadDuration { get; }
        public float DestroyDuration { get; }
        public float ScaleJitterMin { get; }
        public float ScaleJitterMax { get; }

        public StaggerTiming(float spreadDuration, float destroyDuration, float scaleJitterMin, float scaleJitterMax)
        {
            SpreadDuration = System.Math.Max(0f, spreadDuration);
            DestroyDuration = System.Math.Max(0.01f, destroyDuration);
            ScaleJitterMin = scaleJitterMin;
            ScaleJitterMax = scaleJitterMax;
        }
    }
}
