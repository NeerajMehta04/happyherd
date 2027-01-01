using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace HappyHerd.EditorTools
{
    /// <summary>
    /// Builds the web game for players (menu Happy Herd > Build for the Web): code made for speed instead of for a quick
    /// build. The project's own settings are put back afterwards.
    /// </summary>
    static class WebBuild
    {
        const string Output = "Builds/WebGL";

        [MenuItem("Happy Herd/Build for the Web")]
        public static void Build()
        {
            var web = NamedBuildTarget.WebGL;
            var generation = PlayerSettings.GetIl2CppCodeGeneration(web);
            var optimization = Optimization();
            object before = optimization?.GetValue(null);
            WallBake.Run();
            SanctuaryBake.Run();
            try
            {
                PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);
                if (optimization != null) optimization.SetValue(null, Enum.Parse(optimization.PropertyType, "RuntimeSpeed"));
                else Debug.LogWarning("Happy Herd: the web build's code optimization could not be set.");
                var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), Output, BuildTarget.WebGL, BuildOptions.None);
                Debug.Log($"Happy Herd: web build {report.summary.result}, {report.summary.totalSize / 1048576f:0.0} MB in {report.summary.totalTime.TotalMinutes:0.0} minutes.");
            }
            finally
            {
                PlayerSettings.SetIl2CppCodeGeneration(web, generation);
                optimization?.SetValue(null, before);
            }
        }

        /// <summary>It lives in the web module, which not every editor has installed.</summary>
        static System.Reflection.PropertyInfo Optimization() => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.WebGL.UserBuildSettings")).FirstOrDefault(t => t != null)?.GetProperty("codeOptimization");
    }
}
