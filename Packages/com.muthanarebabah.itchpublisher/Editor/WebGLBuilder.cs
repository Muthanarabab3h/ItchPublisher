using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace MuthanaRebabah.ItchPublisher
{
    public static class WebGLBuilder
    {
        /// <summary>Relative to the project. Unity clears the Temp folder when it closes.</summary>
        public const string OutputFolder = "Temp/ItchPublisher/WebGL";

        public static bool IsModuleInstalled =>
            BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL);

        public static string[] EnabledScenes =>
            EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();

        public static BuildSummary Build(string[] scenes)
        {
            // Files from an older build must not be uploaded with the new one.
            FileUtil.DeleteFileOrDirectory(OutputFolder);
            Directory.CreateDirectory(OutputFolder);

            return BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputFolder,
                targetGroup = BuildTargetGroup.WebGL,
                target = BuildTarget.WebGL
            }).summary;
        }
    }
}
