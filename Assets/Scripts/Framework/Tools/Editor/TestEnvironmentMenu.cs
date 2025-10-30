using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SilentHill.Framework.Bootstrap;
using SilentHill.Sample;

namespace SilentHill.Framework.Tools.Editor
{
    public static class TestEnvironmentMenu
    {
        [MenuItem("SilentHill/Test/Generate 10 Test Textures (Resources/Textures)")]
        private static void GenerateTenTestTextures()
        {
            var dirRoot = "Assets/Resources";
            var dir = "Assets/Resources/Textures";
            if (!AssetDatabase.IsValidFolder(dirRoot))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(dir))
            {
                AssetDatabase.CreateFolder(dirRoot, "Textures");
            }

            const int width = 256;
            const int height = 256;

            for (int i = 1; i <= 10; i++)
            {
                // 生成颜色块纹理
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var color = Color.HSVToRGB((i % 10) / 10f, 0.7f, 1f);
                var pixels = new Color[width * height];
                for (int p = 0; p < pixels.Length; p++) pixels[p] = color;
                tex.SetPixels(pixels);
                tex.Apply();

                var bytes = tex.EncodeToPNG();
                Object.DestroyImmediate(tex);

                var assetPath = $"{dir}/TestTex_{i}.png";
                System.IO.File.WriteAllBytes(assetPath, bytes);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Textures", "已在 Resources/Textures 生成 10 个测试贴图。", "OK");
        }
        [MenuItem("SilentHill/Test/Make Sample Prefab (Resources/Prefabs/TestCube)")]
        private static void MakeSamplePrefab()
        {
            var dir = "Assets/Resources/Prefabs";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(dir))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");
            }

            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "TestCube";
            temp.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);

            // 生成并保存默认材质资产
            var matDir = "Assets/Materials";
            if (!AssetDatabase.IsValidFolder(matDir))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }
            var matPath = "Assets/Materials/TestCube_Default.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                mat.color = new Color(0.2f, 0.8f, 1f, 1f);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            var renderer = temp.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;

            var path = "Assets/Resources/Prefabs/TestCube.prefab";
            PrefabUtility.SaveAsPrefabAsset(temp, path, out bool success);
            Object.DestroyImmediate(temp);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (success)
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(path);
                EditorUtility.DisplayDialog("Prefab", "已创建示例预制体：Resources/Prefabs/TestCube", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Prefab", "创建示例预制体失败。", "OK");
            }
        }

        [MenuItem("SilentHill/Test/Make Demo Scene (with GameEntry & Spawner)")]
        private static void MakeDemoScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                var newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

                // 确保有相机与光源（DefaultGameObjects 已有）。

                // 添加 GameEntry
                var entryGO = new GameObject("GameEntry");
                entryGO.AddComponent<GameEntry>();

                // 添加 Spawner
                var spawnerGO = new GameObject("LoaderSpawner");
                spawnerGO.AddComponent<LoaderSpawner>();

                // 保存场景
                var scenesDir = "Assets/Scenes";
                if (!AssetDatabase.IsValidFolder(scenesDir))
                {
                    AssetDatabase.CreateFolder("Assets", "Scenes");
                }
                var scenePath = "Assets/Scenes/Demo.unity";
                EditorSceneManager.SaveScene(newScene, scenePath);
                AssetDatabase.Refresh();

                EditorUtility.DisplayDialog("Scene", "已创建示例场景：Assets/Scenes/Demo.unity", "OK");
                EditorSceneManager.OpenScene(scenePath);
            }
        }
    }
}


