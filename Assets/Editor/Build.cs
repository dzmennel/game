using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Genesis
{
    // Generates version-native serialized assets on first import instead of
    // checking in fragile hand-authored scene or renderer YAML.
    public static class Build
    {
        const string Launch="Assets/Scenes/Genesis.unity";
        const string Renderer="Assets/Settings/GenesisRenderer.asset";
        const string Pipeline="Assets/Settings/GenesisURP.asset";

        [InitializeOnLoadMethod]
        static void OnImport()
        {
            if (!Application.isBatchMode)
                EditorApplication.delayCall+=Initialize;
        }

        [MenuItem("Genesis/Prepare project")]
        static void Initialize()
        {
            if(!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets","Settings");
            if(!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets","Scenes");
            var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer);
            if(!data)
            {
                data=ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data,Renderer);
            }

            var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipeline);
            if(!asset)
            {
                asset=UniversalRenderPipelineAsset.Create(data);
                asset.msaaSampleCount=4;
                asset.shadowDistance=40;
                AssetDatabase.CreateAsset(asset,Pipeline);
            }

            GraphicsSettings.defaultRenderPipeline=asset;
            QualitySettings.renderPipeline=asset;
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Launch))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                if(!EditorSceneManager.SaveScene(scene,Launch))
                    throw new IOException("Could not save launch scene");
                EditorSceneManager.CloseScene(scene,true);
            }
            if(EditorBuildSettings.scenes.Length==0)
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Launch,true)};
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Genesis/Build Windows x64")]
        public static void Windows()
        {
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Windows Build Support is required.");
            Initialize();
            foreach(var name in new[]{"GenesisLit","GenesisBones","GenesisCell","GenesisAbyss","GenesisSpores"})
            {
                var shader=Resources.Load<Shader>(name);
                if(!shader || ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException("Missing or invalid shader "+name);
            }
            Directory.CreateDirectory("Builds/Windows");
            PlayerSettings.companyName="Genesis";
            PlayerSettings.productName="Genesis - Echoes of Life";
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Launch}, target=BuildTarget.StandaloneWindows64,
                locationPathName="Builds/Windows/Genesis.exe", options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build "+report.summary.result);
        }
    }
}
