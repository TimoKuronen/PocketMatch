using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using PocketMatch.Game.Effects;

namespace PocketMatch.Tests
{
    /// <summary>The effect service receives its parent canvas by injection, so the prefab must carry the marker component.</summary>
    public class VfxCanvasPrefabTest
    {
        private const string PrefabPath = "Assets/Prefabs/UI/VFXCanvas.prefab";

        [Test]
        public void VfxCanvasPrefab_CarriesTheRootMarker()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            Assert.IsNotNull(prefab, PrefabPath);
            var root = prefab.GetComponent<VfxCanvasRoot>();
            Assert.IsNotNull(root, "VfxCanvasRoot missing from the prefab");
            Assert.AreSame(prefab.transform, root.Root);
        }
    }
}
