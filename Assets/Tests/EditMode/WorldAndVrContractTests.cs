using System.IO;
using NUnit.Framework;
using Perceptron.Data.Agents;
using Perceptron.Editor;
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
            Assert.GreaterOrEqual(EditorBuildSettings.scenes.Length, 3);
            Assert.AreEqual(PerceptronBootstrapSetupTool.PlazaScenePath, EditorBuildSettings.scenes[0].path, "Index 0 MUST be playable PlazaDeLaCiencia.");
            Assert.AreEqual(PerceptronBootstrapSetupTool.AldeaScenePath, EditorBuildSettings.scenes[1].path);
            Assert.AreEqual(PerceptronBootstrapSetupTool.PersistentCorePath, EditorBuildSettings.scenes[2].path);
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
            foreach (string path in new[] { PerceptronBootstrapSetupTool.PlazaScenePath, PerceptronBootstrapSetupTool.AldeaScenePath })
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
                Assert.GreaterOrEqual(Object.FindObjectsByType<InteractableBase>(FindObjectsSortMode.None).Length, 3);
                Assert.IsNotNull(Object.FindAnyObjectByType<PortalInteractable>());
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
