#if UNITY_IOS
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Quarterback
{
    public static class SimulatorBuild
    {
        [MenuItem("Quarterback/Export iOS Simulator")]
        public static void Export()
        {
            var sdk = PlayerSettings.iOS.sdkVersion;
            var architecture = PlayerSettings.iOS.simulatorSdkArchitecture;
            try
            {
                PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
                PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.iOS,
                    locationPathName = "Builds/iOS-Simulator",
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                        .Select(scene => scene.path).ToArray()
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Simulator export {report.summary.result}");
            }
            finally
            {
                PlayerSettings.iOS.simulatorSdkArchitecture = architecture;
                PlayerSettings.iOS.sdkVersion = sdk;
            }
        }
    }
}
#endif
