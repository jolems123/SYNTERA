#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Syntera.Editor
{
    public static class SynteraEditorTools
    {
        private const string ScenePath="Assets/Syntera/Scenes/City.unity";
        [MenuItem("SYNTERA/Create Starter Scene")]
        public static void CreateScene()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log("Opened existing SYNTERA scene");
                return;
            }
            Directory.CreateDirectory("Assets/Syntera/Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("SYNTERA Boot").AddComponent<Syntera.SynteraGame>();
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("SYNTERA starter scene generated. Press Play.");
        }
        [MenuItem("SYNTERA/Build Windows Player Locally")]
        public static void BuildWindows()
        {
            SynteraReleaseGate.Run();
            CreateScene();
            EnsureRuntimeShadersIncluded();
            Directory.CreateDirectory("Builds/Windows");
            var options=new BuildPlayerOptions {
                scenes=new[]{ScenePath},
                locationPathName="Builds/Windows/SYNTERA.exe",
                target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None
            };
            var report=BuildPipeline.BuildPlayer(options);
            if (report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("SYNTERA Windows build failed: "+report.summary.result);
            Debug.Log("Windows player built locally: Builds/Windows/SYNTERA.exe");
        }
        // Materials and the sky are created at runtime; without this, the player build strips their
        // shaders and Shader.Find returns null (blank screen or flat sky).
        private static void EnsureRuntimeShadersIncluded()
        {
            var so = new SerializedObject(UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings());
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in new[] { "Standard", Syntera.SynteraAtmosphere.SkyShader })
            {
                var shader = Shader.Find(name);
                if (shader == null) throw new System.Exception(name + " shader not found in the editor.");
                bool included = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) included = true;
                if (included) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                Debug.Log("Added " + name + " shader to Always Included Shaders.");
            }
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        public static void BatchBuildWindows()
        {
            BuildWindows();
        }
    }
}
#endif
