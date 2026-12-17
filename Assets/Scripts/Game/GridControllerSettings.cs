using UnityEngine;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    [CreateAssetMenu(fileName = "GridControllerSettings", menuName = "ScriptableObjects/GridControllerSettings", order = 1)]
    public class GridControllerSettings : ScriptableObject
    {
        [Header("Grid Settings")]
        public float tileSize = 1f;

        [Header("Prefab References")]
        public TileView normalTilePrefab;
        public TileView blockedTilePrefab;
        public TileView breakableTilePrefab;
        public RectTransform tileFramePrefab;
    }
}
