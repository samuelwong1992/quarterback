#if UNITY_IOS
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Quarterback
{
    public sealed class ReplayBuild : BuildPlayerProcessor
    {
        const string Output = "Builds/iOS";

        [MenuItem("Quarterback/Export iOS")]
        public static void Export()
        {
            var sdk = PlayerSettings.iOS.sdkVersion;
            try
            {
                PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.iOS,
                    locationPathName = Output,
                    options = Directory.Exists(Path.Combine(Output,"Unity-iPhone.xcodeproj"))
                        ? BuildOptions.AcceptExternalModificationsToPlayer : BuildOptions.None,
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray()
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"iOS export {report.summary.result}");
                ReplayLibraryChecks.Check(Path.Combine(Output,"Data","Raw","ReplayLibrary"));
            }
            finally
            {
                PlayerSettings.iOS.sdkVersion = sdk;
            }
        }

        public override void PrepareForBuild(BuildPlayerContext context)
        {
            if (context.BuildPlayerOptions.target != BuildTarget.iOS) return;
            var root = Path.GetFullPath(Path.Combine(Application.dataPath,"..","ReplayLibrary"));
            var index = Path.Combine(root,"index.json");
            if (!File.Exists(index)) throw new BuildFailedException("Missing local replay library.");
            ReplayLibraryChecks.Check(root);
            var catalog = JsonUtility.FromJson<ReplayLibrary>(File.ReadAllText(index));
            context.AddAdditionalPathToStreamingAssets(index,"ReplayLibrary/index.json");
            foreach (var game in catalog.games)
            {
                var file = game.id + ".json";
                context.AddAdditionalPathToStreamingAssets(Path.Combine(root,file),"ReplayLibrary/"+file);
            }
        }
    }
}
#endif
