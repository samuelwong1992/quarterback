using UnityEditor;
using UnityEngine;

namespace Quarterback
{
    static class SummitImport
    {
        [InitializeOnLoadMethod]
        static void Schedule()
        {
            EditorApplication.delayCall += EnsurePrefab;
        }

        static void EnsurePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Summit54/Resources/Summit54.prefab");
            if (prefab && prefab.GetComponent<Animator>() is Animator animator &&
                animator.runtimeAnimatorController && animator.runtimeAnimatorController.animationClips.Length==29
                && prefab.GetComponent<LODGroup>()) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Summit54/Summit54.fbx"))
                Summit54Preview.Create();
        }
    }
}
