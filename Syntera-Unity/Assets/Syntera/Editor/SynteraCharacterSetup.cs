#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Syntera.Editor
{
    // Turns downloaded human models into characters the game picks up by name.
    //   Assets/Syntera/Art/Characters/Kato_Mercer.fbx   (file name = character, see SynteraCharacterAssets.PrefabKey)
    //   Assets/Syntera/Art/Animations/Idle.fbx, Walk.fbx, Run.fbx, Talk.fbx
    // Every file must be listed in Docs/ASSET_LICENCES.csv first.
    public static class SynteraCharacterSetup
    {
        private const string Characters = "Assets/Syntera/Art/Characters";
        private const string Animations = "Assets/Syntera/Art/Animations";
        private const string ControllerPath = Animations + "/SynteraHuman.controller";
        private const string Output = "Assets/Resources/Characters";
        private static readonly string[] Moves = { "Idle", "Walk", "Run", "Talk" };

        [MenuItem("SYNTERA/Set Up Human Characters")]
        public static void Run()
        {
            Directory.CreateDirectory(Characters);
            Directory.CreateDirectory(Animations);
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();

            var models = Fbx(Characters);
            if (models.Count == 0) { Debug.LogWarning("[SYNTERA] No .fbx files in " + Characters + ". See Docs/CHAPTER_1_DEMO.md."); return; }
            var listed = LicensedFiles();
            var unlisted = models.Concat(Fbx(Animations)).Select(Path.GetFileName).Where(f => !listed.Contains(f)).ToList();
            if (unlisted.Count > 0)
            {
                Debug.LogError("[SYNTERA] Add these files to Docs/ASSET_LICENCES.csv first: " + string.Join(", ", unlisted));
                return;
            }

            var controller = BuildController();
            if (controller == null) return;
            foreach (string path in models) BuildPrefab(path, controller);
            AssetDatabase.SaveAssets();
        }

        private static List<string> Fbx(string folder) =>
            Directory.GetFiles(folder, "*.fbx").Select(p => p.Replace('\\', '/')).ToList();

        // First column of each row is the file name.
        private static HashSet<string> LicensedFiles()
        {
            string csv = Path.Combine(Application.dataPath, "../../Docs/ASSET_LICENCES.csv");
            if (!File.Exists(csv)) return new HashSet<string>();
            return new HashSet<string>(File.ReadAllLines(csv).Skip(1).Select(l => l.Split(',')[0].Trim().Trim('"')));
        }

        private static AnimationClip ImportClip(string move)
        {
            string path = Animations + "/" + move + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return null;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport(); // clips are only listed once the rig is known
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = true;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = move == "Idle" || move == "Talk";
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        private static AnimatorController BuildController()
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (string move in Moves)
            {
                clips[move] = ImportClip(move);
                if (clips[move] != null) continue;
                Debug.LogError("[SYNTERA] Missing or empty animation: " + Animations + "/" + move + ".fbx");
                return null;
            }
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Talking", AnimatorControllerParameterType.Bool);

            // Thresholds match the player's walk (4.5 m/s) and sprint (7 m/s).
            BlendTree tree;
            var move1 = controller.CreateBlendTreeInController("Move", out tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["Idle"], 0f);
            tree.AddChild(clips["Walk"], 2f);
            tree.AddChild(clips["Run"], 6f);

            var machine = controller.layers[0].stateMachine;
            var talk = machine.AddState("Talk");
            talk.motion = clips["Talk"];
            machine.defaultState = move1;
            Link(move1.AddTransition(talk), AnimatorConditionMode.If);
            Link(talk.AddTransition(move1), AnimatorConditionMode.IfNot);
            return controller;
        }

        private static void Link(AnimatorStateTransition transition, AnimatorConditionMode mode)
        {
            transition.hasExitTime = false;
            transition.duration = .25f;
            transition.AddCondition(mode, 0, "Talking");
        }

        private static void BuildPrefab(string path, AnimatorController controller)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            string textures = Characters + "/" + name + "_Textures";
            Directory.CreateDirectory(textures);
            importer.ExtractTextures(textures);
            importer.SaveAndReimport();
            AssetDatabase.Refresh();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var animator = instance.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
                {
                    Debug.LogError("[SYNTERA] " + name + " has no usable human skeleton, so it was skipped.");
                    return;
                }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                PrefabUtility.SaveAsPrefabAsset(instance, Output + "/" + name + ".prefab");
                Debug.Log("[SYNTERA] Character ready: " + name);
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
#endif
