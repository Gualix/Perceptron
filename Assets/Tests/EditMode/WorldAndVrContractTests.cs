using System.IO;
using NUnit.Framework;
using Perceptron.Core.Quests;
using Perceptron.Data.Agents;
using Perceptron.Data.World;
using Perceptron.Editor;
using Perceptron.Gameplay.Agents;
using Perceptron.Gameplay.Interaction;
using Perceptron.Gameplay.Player;
using Perceptron.Gameplay.World;
using Perceptron.XR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perceptron.Tests.EditMode
{
    public sealed class WorldAndVrContractTests
    {
        [Test]
        public void BuildSettings_AndPlayerSettings_MeetPerceptronQuest2Contract()
        {
            Assert.AreEqual("Perceptron", PlayerSettings.productName);
            Assert.AreEqual("com.perceptron.vr", PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android));
            Assert.GreaterOrEqual(EditorBuildSettings.scenes.Length, 8);
            Assert.AreEqual(PerceptronBootstrapSetupTool.AldeaScenePath, EditorBuildSettings.scenes[0].path, "Index 0 MUST be playable AldeaBrisa for Act I.");
            Assert.AreEqual(PerceptronBootstrapSetupTool.PlazaScenePath, EditorBuildSettings.scenes[1].path);
            Assert.AreEqual(PerceptronBootstrapSetupTool.InteriorCasaMitoPath, EditorBuildSettings.scenes[2].path);
            Assert.AreEqual(PerceptronBootstrapSetupTool.InteriorLabLumaPath, EditorBuildSettings.scenes[3].path);
            Assert.AreEqual(PerceptronBootstrapSetupTool.InteriorObservatorioPath, EditorBuildSettings.scenes[4].path);
            Assert.AreEqual(PerceptronBootstrapSetupTool.InteriorTallerPath, EditorBuildSettings.scenes[5].path);
            Assert.AreEqual(PerceptronBootstrapSetupTool.InteriorInvernaderoPath, EditorBuildSettings.scenes[6].path);
            Assert.AreEqual(PerceptronBootstrapSetupTool.PersistentCorePath, EditorBuildSettings.scenes[7].path);
        }

        [Test]
        public void PersistentCore_OwnsSingleOvrCameraRig_AndInputReader()
        {
            Scene s = EditorSceneManager.OpenScene(PerceptronBootstrapSetupTool.PersistentCorePath, OpenSceneMode.Single);
            Assert.IsTrue(s.IsValid());
            Assert.AreEqual(1, Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(Object.FindAnyObjectByType<PerceptronInputReader>());
            Assert.IsNotNull(Object.FindAnyObjectByType<DesktopDioramaSimulator>());
        }

        [Test]
        public void PlazaDeLaCiencia_AndAldeaBrisa_HavePolygonBounds_SkyGradient_Interactables_AndZeroDuplicateRig()
        {
            foreach (string path in new[] { PerceptronBootstrapSetupTool.AldeaScenePath, PerceptronBootstrapSetupTool.PlazaScenePath })
            {
                Assert.IsTrue(File.Exists(path), $"Missing scene: {path}");
                Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Assert.IsTrue(s.IsValid());
                Assert.AreEqual(0, Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length, $"{path} must not duplicate OVRCameraRig.");
                Assert.IsNotNull(RenderSettings.skybox);
                Assert.AreEqual("EmeraldVR/CozyDiorama_SkyGradient", RenderSettings.skybox.shader.name);

                IslandWalkableBounds bounds = Object.FindAnyObjectByType<IslandWalkableBounds>();
                Assert.IsNotNull(bounds);
                Assert.IsTrue(bounds.HasPolygonBounds);
                Assert.AreEqual(12, bounds.WalkablePolygonXZ.Length);

                // Square diagonal outside rounded island must clamp back onto green grass!
                Vector2 clamped = bounds.ClampPointToWalkableXZ(new Vector2(8.5f, 8.5f), out bool wasClamped);
                Assert.IsTrue(wasClamped);
                Assert.Less(clamped.magnitude, 9.2f);

                DioramaCameraRig anchor = Object.FindAnyObjectByType<DioramaCameraRig>();
                Assert.IsNotNull(anchor);
                Assert.GreaterOrEqual(anchor.PitchDegrees, 35f);
                Assert.LessOrEqual(anchor.PitchDegrees, 45f);
                Assert.IsFalse(anchor.UseSolidBackdrop);

                Assert.IsNotNull(Object.FindAnyObjectByType<MitoPlayerController>());
                Assert.GreaterOrEqual(Object.FindObjectsByType<InteractableBase>(FindObjectsSortMode.None).Length, 4);
                Assert.IsNotNull(Object.FindAnyObjectByType<PortalInteractable>());
                Assert.GreaterOrEqual(Object.FindObjectsByType<ScannableDataNode>(FindObjectsSortMode.None).Length, 1);
            }
        }

        [Test]
        public void AldeaBrisa_HasActOneCoreComponents_AndGatedNorthPortal()
        {
            Scene s = EditorSceneManager.OpenScene(PerceptronBootstrapSetupTool.AldeaScenePath, OpenSceneMode.Single);
            Assert.IsTrue(s.IsValid());

            Assert.IsNotNull(Object.FindAnyObjectByType<SteamTerminalInteractable>(), "Missing SteamTerminalInteractable in AldeaBrisa.");
            Assert.IsNotNull(Object.FindAnyObjectByType<ActOneNpcDialogueInteractable>(), "Missing reactive Dra. Luma in AldeaBrisa.");
            Assert.IsNotNull(Object.FindAnyObjectByType<AgentRescueInteractable>(), "Missing Nimbo rescue spot in AldeaBrisa.");
            Assert.GreaterOrEqual(Object.FindObjectsByType<ScannableDataNode>(FindObjectsSortMode.None).Length, 2);

            PortalInteractable[] portals = Object.FindObjectsByType<PortalInteractable>(FindObjectsSortMode.None);
            Assert.AreEqual(3, portals.Length, "AldeaBrisa should have North Portal + Casa Mito door + Lab Luma door.");

            bool sawGatedPlazaPortal = false;
            foreach (PortalInteractable p in portals)
            {
                if (p.TargetSceneName == "PlazaDeLaCiencia")
                {
                    sawGatedPlazaPortal = true;
                    Assert.AreEqual(ActOneFlags.TerminalRestored, p.RequiredFlagId);
                }
            }
            Assert.IsTrue(sawGatedPlazaPortal);
        }

        [Test]
        public void IndependentInteriors_HaveSolidBackdrop_WalkableRoomBounds_AndReturnPortals()
        {
            (string path, string expectedTargetScene, string expectedReturnSpawn)[] interiors =
            {
                (PerceptronBootstrapSetupTool.InteriorCasaMitoPath, "AldeaBrisa", "from_casa_mito"),
                (PerceptronBootstrapSetupTool.InteriorLabLumaPath, "AldeaBrisa", "from_lab_luma"),
                (PerceptronBootstrapSetupTool.InteriorObservatorioPath, "PlazaDeLaCiencia", "from_observatorio"),
                (PerceptronBootstrapSetupTool.InteriorTallerPath, "PlazaDeLaCiencia", "from_taller"),
                (PerceptronBootstrapSetupTool.InteriorInvernaderoPath, "PlazaDeLaCiencia", "from_invernadero")
            };

            foreach (var spec in interiors)
            {
                Assert.IsTrue(File.Exists(spec.path), $"Missing interior scene: {spec.path}");
                Scene s = EditorSceneManager.OpenScene(spec.path, OpenSceneMode.Single);
                Assert.IsTrue(s.IsValid());
                Assert.AreEqual(0, Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length);

                DioramaCameraRig anchor = Object.FindAnyObjectByType<DioramaCameraRig>();
                Assert.IsNotNull(anchor);
                Assert.IsTrue(anchor.UseSolidBackdrop, $"{spec.path} should use cozy solid backdrop.");

                IslandWalkableBounds bounds = Object.FindAnyObjectByType<IslandWalkableBounds>();
                Assert.IsNotNull(bounds);
                Assert.IsTrue(bounds.HasPolygonBounds);
                Assert.AreEqual(4, bounds.WalkablePolygonXZ.Length);

                PortalInteractable exitDoor = Object.FindAnyObjectByType<PortalInteractable>();
                Assert.IsNotNull(exitDoor);
                Assert.AreEqual(spec.expectedTargetScene, exitDoor.TargetSceneName);
                Assert.AreEqual(spec.expectedReturnSpawn, exitDoor.TargetSpawnId);
            }
        }

        [Test]
        public void IslandBuilder_GeneratesPlayableIslandFromConfig_Cleanly()
        {
            IslandConfigSO tempCfg = ScriptableObject.CreateInstance<IslandConfigSO>();
            tempCfg.islandId = "test_bosque_datos";
            tempCfg.displayNameSpanish = "BOSQUE DE DATOS";
            tempCfg.sceneName = "_TempTestIsland_Bosque";
            tempCfg.biome = IslandBiome.DataForest;
            tempCfg.islandRadiusMeters = 8.5f;
            tempCfg.cliffDepthMeters = 9.0f;
            tempCfg.connectSouth = true;

            string generatedScenePath = null;
            try
            {
                generatedScenePath = PerceptronBootstrapSetupTool.BuildIslandSceneFromConfig(tempCfg, registerInBuildSettings: false);
                Assert.IsTrue(File.Exists(generatedScenePath));

                Scene s = EditorSceneManager.OpenScene(generatedScenePath, OpenSceneMode.Single);
                Assert.IsTrue(s.IsValid());
                Assert.IsNotNull(Object.FindAnyObjectByType<IslandWalkableBounds>());
                Assert.IsNotNull(Object.FindAnyObjectByType<MitoPlayerController>());
                Assert.IsNotNull(Object.FindAnyObjectByType<PortalInteractable>());
            }
            finally
            {
                Object.DestroyImmediate(tempCfg);
                if (!string.IsNullOrEmpty(generatedScenePath) && File.Exists(generatedScenePath))
                {
                    EditorSceneManager.OpenScene(PerceptronBootstrapSetupTool.AldeaScenePath, OpenSceneMode.Single);
                    AssetDatabase.DeleteAsset(generatedScenePath);
                }
                string[] tempAssets =
                {
                    "Assets/_Art/ProceduralMeshes/Mesh__TempTestIsland_Bosque_GrassTop.asset",
                    "Assets/_Art/ProceduralMeshes/Mesh__TempTestIsland_Bosque_CliffUpper.asset",
                    "Assets/_Art/ProceduralMeshes/Mesh__TempTestIsland_Bosque_CliffMid.asset",
                    "Assets/_Art/ProceduralMeshes/Mesh__TempTestIsland_Bosque_CliffDeep.asset",
                    "Assets/_Art/Materials/Mat_Grass_DataForest.mat",
                    "Assets/_Art/Materials/Mat_CliffU_DataForest.mat"
                };
                foreach (string a in tempAssets)
                {
                    if (AssetDatabase.LoadAssetAtPath<Object>(a) != null) AssetDatabase.DeleteAsset(a);
                }
            }
        }

        [Test]
        public void Assets_AndPrefabs_MeetQuest2InstancingAndNimboDataContract()
        {
            AgentDefinitionSO nimbo = AssetDatabase.LoadAssetAtPath<AgentDefinitionSO>("Assets/_Data/Agents/Agent_Nimbo.asset");
            Assert.IsNotNull(nimbo);
            Assert.IsNotNull(nimbo.nucleusPrefab);

            string[] requiredMats =
            {
                "Assets/_Art/Materials/Mat_Mito_LowPolyMatte.mat",
                "Assets/_Art/Materials/Mat_HouseA_LowPolyMatte.mat",
                "Assets/_Art/Materials/Mat_LowPolyTrees_Palette.mat",
                "Assets/_Art/Materials/Mat_LowPolyClouds_White.mat"
            };
            foreach (string mp in requiredMats)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(mp);
                Assert.IsNotNull(m, $"Missing material: {mp}");
                Assert.IsTrue(m.enableInstancing, $"Material {mp} must enable GPU Instancing.");
            }
        }
    }
}
