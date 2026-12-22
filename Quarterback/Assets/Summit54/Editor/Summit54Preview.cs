using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;

using UnityEngine;

// Build a portable URP prefab from the single baked take.
internal static class Summit54Preview
{
    const string Folder = "Assets/Summit54/";
    const string Model = Folder + "Summit54.fbx";

    [MenuItem("Tools/Quarterback/Create Summit 54 Preview")]
    public static void Create()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("This preview requires URP.");
        foreach (var file in new[] { "SkinNormal.png", "Skin.png", "Pants.jpg", "Cleats.jpg", "Jersey.png", "Receiver.png", "Lineman.png" })
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath(Folder + file);
            if (file == "SkinNormal.png") texture.textureType = TextureImporterType.NormalMap;
            texture.mipmapEnabled = true;
            texture.isReadable = false;
            var settings = texture.GetPlatformTextureSettings("iPhone");
            settings.overridden = true;
            settings.maxTextureSize = (file == "Jersey.png" || file == "Receiver.png" || file == "Lineman.png") ? 2048 : 1024;
            settings.format = TextureImporterFormat.ASTC_6x6;
            texture.SetPlatformTextureSettings(settings);
            texture.SaveAndReimport();
        }

        var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        // Read the actual bind transforms in Unity coordinates before importing
        // the take. Frame one is a crouch and cannot serve as the reference pose.
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = false;
        importer.optimizeGameObjects = false;
        importer.isReadable = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.SaveAndReimport();
        var bind = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var joints = bind.GetComponentsInChildren<Transform>(true);
        var human = HumanTrait.BoneName.Where(key => joints.Any(t => t.name == key))
            .Select(key => new HumanBone {
                boneName = key, humanName = key, limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
        if (human.Length != 22) throw new InvalidOperationException("Expected 22 mapped T-pose joints.");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.humanDescription = new HumanDescription {
            human = human,
            skeleton = joints.Select(t => new SkeletonBone {
                name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
            }).ToArray(),
            upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f,
            armStretch = .05f, legStretch = .05f, hasTranslationDoF = false
        };
        importer.animationCompression = ModelImporterAnimationCompression.Optimal;
        importer.SaveAndReimport();
        var take = importer.defaultClipAnimations.Single();
        float origin = take.firstFrame;
        float rate = (take.lastFrame - origin) / 722f;
        if (rate <= 0) throw new InvalidOperationException("Missing football animation timeline.");
        ModelImporterClipAnimation Slice(string name, int first, int last)
        {
            var clip = importer.defaultClipAnimations.Single();
            clip.name = name;
            clip.firstFrame = origin + (first - 1) * rate;
            clip.lastFrame = origin + (last - 1) * rate;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            clip.loopTime = last<=151 || name=="Carry" || name=="Drop" ||
                name=="Protect" || name=="Anchor" || name=="Bull" || name=="Swim" || name=="Rip" || name=="Set";
            return clip;
        }
        importer.clipAnimations = new[] {
            Slice("Read",1,49), Slice("Run",51,65), Slice("CutRight",67,81),
            Slice("CutLeft",83,97), Slice("Right",99,115), Slice("Left",117,133),
            Slice("Back",135,151),
            Slice("Release",153,177),
            Slice("BreakLeft",179,203),
            Slice("BreakRight",205,229),
            Slice("Catch",231,255),
            Slice("HighCatch",257,281),
            Slice("LowCatch",283,307),
            Slice("Traffic",309,333),
            Slice("Pick",335,359),
            Slice("Swat",361,385),
            Slice("FlipLeft",387,411),
            Slice("FlipRight",413,437),
            Slice("Protect",439,463),
            Slice("Bull",465,489),
            Slice("Swim",491,515),
            Slice("Rip",517,541),
            Slice("Drop",543,567),
            Slice("Pass",569,593),
            Slice("Carry",595,619),
            Slice("JukeLeft",621,645),
            Slice("JukeRight",647,671),
            Slice("Anchor",673,697),
            Slice("Set",699,723)
        };
        importer.SaveAndReimport();

        var loops = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        foreach (var part in importer.clipAnimations)
            if (!loops.ContainsKey(part.name) || !loops[part.name].humanMotion)
                throw new InvalidOperationException("Missing Humanoid clip " + part.name);
        if (!AssetDatabase.IsValidFolder(Folder + "Resources"))
            AssetDatabase.CreateFolder(Folder.TrimEnd('/'), "Resources");
        string output = Folder + "Materials";
        if (!AssetDatabase.IsValidFolder(output))
            AssetDatabase.CreateFolder(Folder.TrimEnd('/'), "Materials");

        var player = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        try
        {
            player.name = "Summit 54";
            var animator = player.GetComponent<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("Check the Humanoid avatar in the FBX Rig tab.");
            var path = Folder + "Summit.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var part in importer.clipAnimations)
            {
                var state = machine.states.Select(x => x.state).FirstOrDefault(x => x.name == part.name);
                if (!state) state = machine.AddState(part.name);
                state.motion = loops[part.name];
                if (part.name == "Read") machine.defaultState = state;
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            var skins = player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var group = player.GetComponent<LODGroup>() ?? player.AddComponent<LODGroup>();
            var levels = new LOD[2];
            for (int i = 0; i < levels.Length; i++)
            {
                var skin = skins.Single(x => x.name == "Uniform"+i);
                skin.quality = SkinQuality.Bone4;
                skin.localBounds = new Bounds(skin.localBounds.center,Vector3.Max(skin.localBounds.size,Vector3.one*2.6f));
                levels[i] = new LOD(i == 0 ? .28f : .012f, new Renderer[] {skin});
            }
            group.SetLODs(levels);
            group.RecalculateBounds();
            foreach (var renderer in player.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(source =>
                    MakeMaterial(source.name, shader, output)).ToArray();
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, Folder + "Resources/Summit54.prefab");
            if (!prefab) throw new InvalidOperationException("Failed to save Summit 54.");
            // Standalone variants share all meshes, materials, clips and avatar.
            SaveBuild(player,"Receiver",new Vector3(.92f,.98f,.92f));
            SaveBuild(player,"Lineman",new Vector3(1.12f,1.025f,1.1f));
            AssetDatabase.SaveAssets();
            Validate();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }
        finally { UnityEngine.Object.DestroyImmediate(player); }
    }

    [MenuItem("Tools/Quarterback/Validate Summit players")]
    public static void Validate()
    {
        foreach (var variant in new[] { "Resources/Summit54", "Receiver", "Lineman" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder+variant+".prefab");
            if (!prefab) throw new InvalidOperationException("Missing player "+variant);
            var animator = prefab.GetComponent<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman ||
                !animator.runtimeAnimatorController || animator.runtimeAnimatorController.animationClips
                    .Where(c => c.humanMotion).Select(c => c.name).Distinct().Count()!=29)
                throw new InvalidOperationException("Invalid Humanoid or motion set for "+variant);
            var levels = prefab.GetComponent<LODGroup>().GetLODs();
            if (levels.Length!=2) throw new InvalidOperationException("Missing detail level for "+variant);
            var jersey = variant=="Resources/Summit54" ? "Jersey" : variant;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+jersey+".png");
            for (int i=0; i<levels.Length; i++)
            {
                var skin = levels[i].renderers.Single() as SkinnedMeshRenderer;
                if (!skin || !texture || !skin.sharedMaterials.Any(m => m && m.GetTexture("_BaseMap")==texture))
                    throw new InvalidOperationException("Missing jersey for "+variant);
                var mesh = skin.sharedMesh;
                long indices = 0;
                for (int slot=0; slot<mesh.subMeshCount; slot++) indices += mesh.GetIndexCount(slot);
                if (mesh.subMeshCount>7 || indices/3>(i==0 ? 30000 : 13000))
                    throw new InvalidOperationException("Unexpected mobile mesh budget for "+variant);
            }
        }
        Debug.Log("Validated the three Summit Humanoid prefabs, animations, jerseys and detail levels.");
    }

    static void SaveBuild(GameObject player,string name,Vector3 size)
    {
        var original = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Materials/S54_Jersey.mat");
        var scale = player.transform.localScale;
        player.transform.localScale = Vector3.Scale(scale,size);
        var kitPath = Folder+"Materials/"+name+".mat";
        var kit = AssetDatabase.LoadAssetAtPath<Material>(kitPath);
        if (!kit)
        {
            kit = new Material(original) { name = name };
            kit.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+".png"));
            AssetDatabase.CreateAsset(kit,kitPath);
        }
        foreach (var skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            skin.sharedMaterials = skin.sharedMaterials.Select(m =>
                m == original ? kit : m).ToArray();
        PrefabUtility.SaveAsPrefabAsset(player,Folder+name+".prefab");
        foreach (var skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            skin.sharedMaterials = skin.sharedMaterials.Select(m => m == kit ? original : m).ToArray();
        player.transform.localScale = scale;
    }

    static Material MakeMaterial(string name, Shader shader, string output)
    {
        string path = output + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing) return existing;
        var mat = new Material(shader) { name = name };
        string map = null;
        string tint = "#FAFAF7";
        float metallic = 0, smoothness = .28f;
        switch (name)
        {
            case "S54_Jersey": map = "Jersey.png"; break;
            case "S54_Pants": map = "Pants.jpg"; break;
            case "S54_Cleats": map = "Cleats.jpg"; smoothness = .43f; break;
            case "S54_Skin":
                map = "Skin.png";
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "SkinNormal.png"));
                mat.EnableKeyword("_NORMALMAP");
                smoothness = .42f;
                break;
            case "S54_Shell": tint = "#A47933"; metallic = .68f; smoothness = .76f; break;
            case "S54_Facemask": tint = "#241D27"; smoothness = .66f; break;
            case "S54_Belt": tint = "#65142B"; break;
            case "S54_Padding": tint = "#757982"; break;
        }
        if (map != null) mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + map));
        ColorUtility.TryParseHtmlString(tint, out var color);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
