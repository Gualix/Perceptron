using System.IO;
using Perceptron.Data.World;
using UnityEditor;
using UnityEngine;

namespace Perceptron.Editor
{
    /// <summary>
    /// Editor window ("Perceptron — Island Builder") that creates or regenerates standalone floating island scenes
    /// directly from an IslandConfigSO asset (PER-026).
    /// </summary>
    public sealed class PerceptronIslandBuilderWindow : EditorWindow
    {
        private IslandConfigSO _selectedConfig;
        private UnityEditor.Editor _cachedInspector;
        private bool _registerInBuildSettings = true;
        private Vector2 _scroll;

        [MenuItem("Perceptron/Island Builder...", false, 20)]
        public static void OpenWindow()
        {
            PerceptronIslandBuilderWindow win = GetWindow<PerceptronIslandBuilderWindow>("Island Builder");
            win.minSize = new Vector2(420f, 480f);
            win.Show();
        }

        private void OnDisable()
        {
            if (_cachedInspector != null) DestroyImmediate(_cachedInspector);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("PERCEPTRON — Island Builder", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Genera o actualiza una isla flotante jugable (malla facetada de 12 lados, límites poligonales IslandWalkableBounds, cielo degradado, nubes, Mito, Nimbo y portales cardinales) a partir de un IslandConfigSO.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            EditorGUI.BeginChangeCheck();
            _selectedConfig = (IslandConfigSO)EditorGUILayout.ObjectField("Configuración de Isla", _selectedConfig, typeof(IslandConfigSO), false);
            if (EditorGUI.EndChangeCheck() && _cachedInspector != null)
            {
                DestroyImmediate(_cachedInspector);
            }

            if (GUILayout.Button("Crear Nuevo IslandConfigSO...", GUILayout.Height(26f)))
            {
                CreateNewConfigAsset();
            }

            if (_selectedConfig == null)
            {
                EditorGUILayout.Space(12f);
                EditorGUILayout.LabelField("Selecciona o crea un asset IslandConfigSO para comenzar.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            EditorGUILayout.Space(8f);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (_cachedInspector == null)
            {
                _cachedInspector = UnityEditor.Editor.CreateEditor(_selectedConfig);
            }
            _cachedInspector.OnInspectorGUI();
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(8f);
            _registerInBuildSettings = EditorGUILayout.ToggleLeft("Registrar escena en Build Settings (después de las islas principales)", _registerInBuildSettings);

            GUI.backgroundColor = new Color(0.24f, 0.78f, 0.62f, 1f);
            if (GUILayout.Button($"Generar Escena '{_selectedConfig.sceneName}.unity'", GUILayout.Height(36f)))
            {
                EditorUtility.SetDirty(_selectedConfig);
                AssetDatabase.SaveAssets();
                string scenePath = PerceptronBootstrapSetupTool.BuildIslandSceneFromConfig(_selectedConfig, _registerInBuildSettings);
                Debug.Log($"[Island Builder] Escena generada exitosamente en: {scenePath}");
            }
            GUI.backgroundColor = Color.white;
        }

        private void CreateNewConfigAsset()
        {
            const string folder = "Assets/_Data/World";
            Directory.CreateDirectory(folder);
            string path = EditorUtility.SaveFilePanelInProject(
                "Crear IslandConfigSO",
                "Island_NuevaRegion",
                "asset",
                "Elige el nombre para la configuración de la nueva isla flotante.",
                folder);

            if (string.IsNullOrWhiteSpace(path)) return;

            IslandConfigSO created = CreateInstance<IslandConfigSO>();
            string baseName = Path.GetFileNameWithoutExtension(path);
            created.islandId = baseName.ToLowerInvariant();
            created.sceneName = baseName.Replace("Island_", string.Empty);
            created.displayNameSpanish = created.sceneName.ToUpperInvariant();
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssets();
            _selectedConfig = created;
            if (_cachedInspector != null) DestroyImmediate(_cachedInspector);
        }
    }
}
