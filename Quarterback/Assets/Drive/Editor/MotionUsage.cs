#if UNITY_EDITOR && UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Quarterback
{
    static class MotionUsage
    {
        [PostProcessBuild(100)]
        public static void AddPurposeString(BuildTarget target, string output)
        {
            if (target != BuildTarget.iOS) return;
            string projectPath = PBXProject.GetPBXProjectPath(output);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AVFoundation.framework", false);
            project.WriteToFile(projectPath);
            string path = Path.Combine(output, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            const string key = "NSMotionUsageDescription";
            if (plist.root.values.ContainsKey(key)) return;
            plist.root.SetString(key, "Quarterback uses device motion to let you look around the field.");
            plist.WriteToFile(path);
        }
    }
}
#endif
