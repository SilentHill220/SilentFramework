using UnityEditor;
using UnityEngine;

namespace SilentHill.Framework.Bootstrap.Editor
{
    public static class GameEntryMenu
    {
        [MenuItem("SilentHill/Add GameEntry to Scene")]
        private static void AddGameEntry()
        {
            var existing = Object.FindObjectOfType<GameEntry>();
            if (existing != null)
            {
                Selection.activeObject = existing.gameObject;
                EditorUtility.DisplayDialog("GameEntry", "场景中已存在 GameEntry，已为你选中。", "OK");
                return;
            }

            var go = new GameObject("GameEntry");
            go.AddComponent<GameEntry>();
            Selection.activeObject = go;
        }
    }
}


