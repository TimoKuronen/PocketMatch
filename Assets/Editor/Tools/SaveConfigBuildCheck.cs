using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using PocketMatch.Save;

namespace PocketMatch.Editor.Tools
{
    /// <summary>
    /// Stops a release build that would ship with the development save key. Batch mode builds are exempt: they
    /// verify compilation and are not distributed.
    /// </summary>
    public class SaveConfigBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (Application.isBatchMode || (report.summary.options & BuildOptions.Development) != 0)
                return;

            string path = Path.Combine(Application.streamingAssetsPath, "save-config.json");
            var config = File.Exists(path) ? JsonUtility.FromJson<SaveConfig>(File.ReadAllText(path)) : null;

            if (config == null || !config.IsValid)
                throw new BuildFailedException("Release builds need a save-config.json with a 32 character key in StreamingAssets.");
        }
    }
}
