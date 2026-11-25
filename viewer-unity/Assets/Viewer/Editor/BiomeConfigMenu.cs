using System.IO;
using UnityEditor;
using UnityEngine;

namespace TccViewer.EditorTools
{
    public static class BiomeConfigMenu
    {
        private const string AssetPath = "Assets/Viewer/Resources/BiomeConfig.asset";

        [MenuItem("TCC/Criar BiomeConfig editável")]
        public static void Create()
        {
            var existing = AssetDatabase.LoadAssetAtPath<BiomeConfig>(AssetPath);
            if (existing != null) { Selection.activeObject = existing; EditorGUIUtility.PingObject(existing); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            BiomeConfig cfg = BiomeConfig.CreateDefault();
            AssetDatabase.CreateAsset(cfg, AssetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = cfg;
            EditorGUIUtility.PingObject(cfg);
            Debug.Log($"BiomeConfig criado em {AssetPath}. Ajuste alturas/cores e dê Play.");
        }
    }
}
