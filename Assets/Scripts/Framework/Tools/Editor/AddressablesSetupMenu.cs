using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SilentHill.Framework.Bootstrap;
using SilentHill.Sample;

namespace SilentHill.Framework.Tools.Editor
{
    public static class AddressablesSetupMenu
    {
        [MenuItem("SilentHill/Addressables/Setup Test Assets & Create TestLoad Scene")]
        private static void SetupAddressablesAndCreateScene()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                settings = AddressableAssetSettings.Create(AddressableAssetSettingsDefaultObject.kDefaultConfigFolder, "AddressableAssetSettings", true, true);
                AddressableAssetSettingsDefaultObject.Settings = settings;
            }

            // 确保有测试分组
            var group = settings.FindGroup("TestAssets");
            if (group == null)
            {
                group = settings.CreateGroup("TestAssets", false, false, false, null, typeof(BundledAssetGroupSchema));
            }

            // 确保 Resources/Prefabs/TestCube.prefab 存在（可用先前菜单生成）
            var prefabPath = "Assets/Resources/Prefabs/TestCube.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                var guid = AssetDatabase.AssetPathToGUID(prefabPath);
                var entry = settings.CreateOrMoveEntry(guid, group);
                entry.SetAddress("Prefabs/TestCube");
            }

            // 可选：把 10 张测试纹理也标成 Addressable（键与 Resources 路径一致）
            for (int i = 1; i <= 10; i++)
            {
                var texPath = $"Assets/Resources/Textures/TestTex_{i}.png";
                var guid = AssetDatabase.AssetPathToGUID(texPath);
                if (!string.IsNullOrEmpty(guid))
                {
                    var entry = settings.CreateOrMoveEntry(guid, group);
                    entry.SetAddress($"Textures/TestTex_{i}");
                }
            }

            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, null, true);
            AssetDatabase.SaveAssets();

            // 创建并保存 TestLoad 场景
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
                var entryGO = new GameObject("GameEntry");
                entryGO.AddComponent<GameEntry>();

                var spawnerGO = new GameObject("AddressablesMassSpawner");
                var spawner = spawnerGO.AddComponent<AddressablesMassSpawner>();

                // 创建 Canvas + 两个按钮（Create / Release）
                var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);

                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

                // 按钮 Create
                var btnCreateGO = AddressablesSetupMenuHelpers.CreateUIButton(canvas.transform, new Vector2(120, -60), "Create 100");
                var btnCreate = btnCreateGO.GetComponent<Button>();

                // 按钮 Release
                var btnReleaseGO = AddressablesSetupMenuHelpers.CreateUIButton(canvas.transform, new Vector2(120, -120), "Release All");
                var btnRelease = btnReleaseGO.GetComponent<Button>();

                // 绑定 UI 控制器
                var uiGO = new GameObject("TestLoadUI");
                var ui = uiGO.AddComponent<TestLoadUI>();
                uiGO.transform.SetParent(canvas.transform, false);
                // 通过 SerializedObject 赋值序列化字段
                var so = new SerializedObject(ui);
                so.FindProperty("_spawner").objectReferenceValue = spawner;
                so.FindProperty("_btnCreate").objectReferenceValue = btnCreate;
                so.FindProperty("_btnRelease").objectReferenceValue = btnRelease;
                so.ApplyModifiedPropertiesWithoutUndo();

                var dir = "Assets/Scenes";
                if (!AssetDatabase.IsValidFolder(dir))
                {
                    AssetDatabase.CreateFolder("Assets", "Scenes");
                }
                var scenePath = "Assets/Scenes/TestLoad.unity";
                EditorSceneManager.SaveScene(scene, scenePath);
                EditorSceneManager.OpenScene(scenePath);
            }

            EditorUtility.DisplayDialog("Addressables", "已标记示例资源并创建 TestLoad 场景。", "OK");
        }

        [MenuItem("SilentHill/Addressables/Mark CSV As Addressable (Assets/Data/CSV)")]
        private static void MarkCsvAsAddressable()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                settings = AddressableAssetSettings.Create(AddressableAssetSettingsDefaultObject.kDefaultConfigFolder, "AddressableAssetSettings", true, true);
                AddressableAssetSettingsDefaultObject.Settings = settings;
            }
            var group = settings.FindGroup("Tables");
            if (group == null)
            {
                group = settings.CreateGroup("Tables", false, false, false, null, typeof(BundledAssetGroupSchema));
            }
            var root = "Assets/Data/CSV";
            if (!AssetDatabase.IsValidFolder(root))
            {
                EditorUtility.DisplayDialog("Mark CSV", "未找到 Assets/Data/CSV 目录。", "OK");
                return;
            }
            var paths = System.IO.Directory.GetFiles(root, "*.csv", System.IO.SearchOption.AllDirectories);
            foreach (var p in paths)
            {
                var path = p.Replace('\\', '/');
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid)) continue;
                var rel = path.Substring("Assets/".Length);
                var address = rel; // 例如 Data/CSV/hero.csv
                var entry = settings.CreateOrMoveEntry(guid, group);
                entry.SetAddress(address);
            }
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, null, true);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Mark CSV", "已将 CSV 资源标记为 Addressable。", "OK");
        }
    }

    internal static class AddressablesSetupMenuHelpers
    {
        public static GameObject CreateUIButton(Transform parent, Vector2 anchoredPos, string text)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200, 48);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = anchoredPos;

            var img = go.GetComponent<Image>();
            img.color = new Color(0.15f, 0.5f, 0.9f, 0.9f);

            var textGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(go.transform, false);
            var trt = textGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var t = textGO.GetComponent<Text>();
            t.text = text;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return go;
        }
    }
}


