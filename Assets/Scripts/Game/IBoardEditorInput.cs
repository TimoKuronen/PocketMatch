#if UNITY_EDITOR
using UnityEngine;

namespace PocketMatch.Game
{
    /// <summary>Board actions that exist only for testing levels in the Editor.</summary>
    public interface IBoardEditorInput
    {
        void DestroyTargetTile(Vector2Int origin);
    }
}
#endif
