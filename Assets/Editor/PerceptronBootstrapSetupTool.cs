using System;
using System.Collections.Generic;
using System.IO;
using Perceptron.Core.Agents;
using Perceptron.Core.Quests;
using Perceptron.Data.Agents;
using Perceptron.Data.Challenges;
using Perceptron.Data.World;
using Perceptron.Gameplay.Agents;
using Perceptron.Gameplay.Interaction;
using Perceptron.Gameplay.Player;
using Perceptron.Gameplay.World;
using Perceptron.XR;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Perceptron.Editor
{
    /// <summary>
    /// Clean, single-click bootstrapper for PERCEPTRON (Unity 6.3 LTS · Meta Quest 2/3):
    /// 1) Generates Persistent_Core.unity (single OVRCameraRig + OVRManager + PerceptronInputReader + DesktopDioramaSimulator)
    /// 2) Imports & optimizes all Low-Poly 3D prefabs (Mito 3D, houseA, 4 Trees, 6 Clouds, provisional Nimbo)
    /// 3) Creates ScriptableObjects (Agent_Nimbo, Island configs, Nimbo Crystal Challenge)
    /// 4) Generates connected floating islands & interiors:
    ///    AldeaBrisa (Index 0), PlazaDeLaCiencia (Index 1), Interior_CasaMito (Index 2), Interior_LabLuma (Index 3), Persistent_Core (Index 4)
    /// </summary>
    public static class PerceptronBootstrapSetupTool
    {
        public const string PersistentCorePath = "Assets/_Scenes/Persistent_Core.unity";
        public const string PlazaScenePath = "Assets/_Scenes/PlazaDeLaCiencia.unity";
        public const string AldeaScenePath = "Assets/_Scenes/AldeaBrisa.unity";
        public const string InteriorCasaMitoPath = "Assets/_Scenes/Interior_CasaMito.unity";
        public const string InteriorLabLumaPath = "Assets/_Scenes/Interior_LabLuma.unity";
        public const string InteriorObservatorioPath = "Assets/_Scenes/Interior_Observatorio.unity";
        public const string InteriorTallerPath = "Assets/_Scenes/Interior_Taller.unity";
        public const string InteriorInvernaderoPath = "Assets/_Scenes/Interior_Invernadero.unity";

        private const string ArtRoot = "Assets/_Art";
        private const string MatsFolder = ArtRoot + "/Materials";
        private const string MeshesFolder = ArtRoot + "/ProceduralMeshes";
        private const string PrefabsFolder = ArtRoot + "/Prefabs";
        private const string SkyMatPath = MatsFolder + "/Mat_Perceptron_SkyGradient.mat";

        private static readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();

        [MenuItem("Perceptron/Generar Proyecto Completo (Escenas + Prefabs + Data)", false, 10)]
        public static void BuildCleanProjectAll()
        {
            _matCache.Clear();
            Directory.CreateDirectory(MatsFolder);
            Directory.CreateDirectory(MeshesFolder);
            Directory.CreateDirectory(PrefabsFolder);
            Directory.CreateDirectory("Assets/_Scenes");

            // 1) Persistent_Core.unity (single authoritative OVRCameraRig)
            BuildPersistentCoreScene();

            // 2) Import & optimize 3D Low-Poly Prefabs
            GameObject mitoPrefab = ImportAndBuildMitoPrefab();
            GameObject housePrefab = ImportAndBuildHouseAPrefab();
            GameObject[] treePrefabs = ImportAndBuildTreePrefabs();
            GameObject[] cloudPrefabs = ImportAndBuildCloudPrefabs();
            GameObject nimboPrefab = BuildProvisionalNimboPrefab();

            // 3) Create ScriptableObject data assets
            ChallengeDefinitionSO nimboChallenge = CreateCoreDataAssets(nimboPrefab);

            // 4) Build connected floating islands & all 5 independent building interiors
            Material skyMat = CreateOrUpdateSkyGradientMaterial();
            BuildAldeaBrisaScene(skyMat, mitoPrefab, housePrefab, treePrefabs, cloudPrefabs, nimboPrefab, nimboChallenge);
            BuildPlazaDeLaCienciaScene(skyMat, mitoPrefab, treePrefabs, cloudPrefabs, nimboPrefab);
            BuildInteriorCasaMitoScene(mitoPrefab, nimboPrefab);
            BuildInteriorLabLumaScene(mitoPrefab, nimboPrefab, nimboChallenge);
            BuildInteriorObservatorioScene(mitoPrefab, nimboPrefab);
            BuildInteriorTallerScene(mitoPrefab, nimboPrefab);
            BuildInteriorInvernaderoScene(mitoPrefab, nimboPrefab);

            // 5) Build Settings: Index 0 MUST be playable starter island (AldeaBrisa)!
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(AldeaScenePath, true),
                new EditorBuildSettingsScene(PlazaScenePath, true),
                new EditorBuildSettingsScene(InteriorCasaMitoPath, true),
                new EditorBuildSettingsScene(InteriorLabLumaPath, true),
                new EditorBuildSettingsScene(InteriorObservatorioPath, true),
                new EditorBuildSettingsScene(InteriorTallerPath, true),
                new EditorBuildSettingsScene(InteriorInvernaderoPath, true),
                new EditorBuildSettingsScene(PersistentCorePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Perceptron] Clean project generated: AldeaBrisa (0), Plaza (1), 5 Rich Interiors (2..6) & Persistent_Core (7)!");
        }

        // =========================================================================
        // 1) PERSISTENT CORE (Single OVRCameraRig)
        // =========================================================================

        private static void BuildPersistentCoreScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;

            GameObject rigInstance = null;
            string[] guids = AssetDatabase.FindAssets("OVRCameraRig t:Prefab");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.EndsWith("/OVRCameraRig.prefab", StringComparison.OrdinalIgnoreCase))
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab != null)
                    {
                        rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                        break;
                    }
                }
            }

            if (rigInstance == null)
            {
                rigInstance = new GameObject("OVRCameraRig");
                rigInstance.AddComponent<OVRCameraRig>();
            }
            rigInstance.name = "OVRCameraRig";

            OVRManager mgr = rigInstance.GetComponent<OVRManager>() ?? rigInstance.AddComponent<OVRManager>();
            mgr.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;

            PerceptronInputReader input = rigInstance.GetComponent<PerceptronInputReader>() ?? rigInstance.AddComponent<PerceptronInputReader>();
            DesktopDioramaSimulator sim = rigInstance.GetComponent<DesktopDioramaSimulator>() ?? rigInstance.AddComponent<DesktopDioramaSimulator>();
            OVRCameraRig rigComp = rigInstance.GetComponent<OVRCameraRig>();
            sim.ConfigureReferences(rigComp != null && rigComp.centerEyeAnchor != null ? rigComp.centerEyeAnchor : rigInstance.transform, input);

            EditorSceneManager.SaveScene(scene, PersistentCorePath);
            Debug.Log("[Perceptron] Persistent_Core.unity built.");
        }

        // =========================================================================
        // 2) OPTIMIZED LOW-POLY PREFABS (Mito, HouseA, Trees, Clouds, Nimbo)
        // =========================================================================

        private static GameObject ImportAndBuildMitoPrefab()
        {
            const string fbxPath = ArtRoot + "/Models/Characters/HeroMito.fbx";
            const string texFolder = ArtRoot + "/Models/Characters/Textures";
            const string animPath = ArtRoot + "/Prefabs/Mito3DAnimator.controller";
            const string prefabPath = PrefabsFolder + "/Prefab_Mito_3D.prefab";

            if (!File.Exists(fbxPath)) return null;

            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi != null)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                mi.SaveAndReimport();

                ModelImporterClipAnimation[] clips = mi.clipAnimations.Length > 0 ? mi.clipAnimations : mi.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    for (int i = 0; i < clips.Length; i++) clips[i].loopTime = true;
                    mi.clipAnimations = clips;
                    mi.SaveAndReimport();
                }
            }

            Texture2D albedo = FindFirstAlbedoTexture(texFolder);
            Material mat = CreateOrUpdateTexturedMat("Mat_Mito_LowPolyMatte", albedo, 1024, compressedMipmaps: true, smoothness: 0.08f);

            AnimationClip idleClip = null, walkClip = null;
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                {
                    if (c.name.IndexOf("walk", StringComparison.OrdinalIgnoreCase) >= 0) walkClip = c;
                    else if (idleClip == null || c.name.IndexOf("wait", StringComparison.OrdinalIgnoreCase) >= 0) idleClip = c;
                }
            }

            if (File.Exists(animPath)) AssetDatabase.DeleteAsset(animPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(animPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState sIdle = sm.AddState("Idle");
            sIdle.motion = idleClip;
            AnimatorState sWalk = sm.AddState("Walk");
            sWalk.motion = walkClip != null ? walkClip : idleClip;
            sm.defaultState = sIdle;

            var toWalk = sIdle.AddTransition(sWalk);
            toWalk.hasExitTime = false; toWalk.duration = 0.12f;
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            var toIdle = sWalk.AddTransition(sIdle);
            toIdle.hasExitTime = false; toIdle.duration = 0.12f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject root = new GameObject("Hero_Mito_3D");
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            inst.name = "Model_Mesh";
            Bounds b = NormalizeAndAssignMaterial(inst, mat, targetHeight: 1.725f);
            Animator anim = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[Perceptron] Mito prefab built 1.5x (nativeH={b.size.y:F2}m -> 1.725m).");
            return saved;
        }

        private static GameObject ImportAndBuildHouseAPrefab()
        {
            const string fbxPath = ArtRoot + "/Models/Buildings/houseA.fbx";
            const string texFolder = ArtRoot + "/Models/Buildings/Textures";
            const string prefabPath = PrefabsFolder + "/Prefab_HouseA_3D.prefab";
            if (!File.Exists(fbxPath)) return null;

            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi != null)
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.SaveAndReimport();
            }

            Texture2D albedo = FindFirstAlbedoTexture(texFolder);
            Material mat = CreateOrUpdateTexturedMat("Mat_HouseA_LowPolyMatte", albedo, 1024, compressedMipmaps: true, smoothness: 0.08f);

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject root = new GameObject("Building_HouseA_3D");
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            inst.name = "Model_Mesh";
            NormalizeAndAssignMaterial(inst, mat, targetHeight: 3.45f);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.55f, 0f);
            col.size = new Vector3(3.05f, 3.10f, 2.65f);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject[] ImportAndBuildTreePrefabs()
        {
            const string folder = ArtRoot + "/Models/Trees";
            const string palPath = folder + "/TreePalette.png";
            (string obj, string prefab, float h)[] specs =
            {
                ("01_RoundTree.obj",   "Prefab_Tree_01_Round.prefab",   3.55f),
                ("02_ClusterTree.obj", "Prefab_Tree_02_Cluster.prefab", 3.80f),
                ("03_PineTree.obj",    "Prefab_Tree_03_Pine.prefab",    3.90f),
                ("04_TallTree.obj",    "Prefab_Tree_04_Tall.prefab",    4.15f)
            };

            ConfigurePaletteTexture(palPath);
            Material mat = CreateOrUpdateTexturedMat("Mat_LowPolyTrees_Palette", AssetDatabase.LoadAssetAtPath<Texture2D>(palPath), 256, compressedMipmaps: false, smoothness: 0.08f);

            GameObject[] results = new GameObject[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                string objPath = $"{folder}/{specs[i].obj}";
                if (!File.Exists(objPath)) continue;
                ModelImporter mi = AssetImporter.GetAtPath(objPath) as ModelImporter;
                if (mi != null) { mi.animationType = ModelImporterAnimationType.None; mi.importAnimation = false; mi.SaveAndReimport(); }

                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
                GameObject root = new GameObject(Path.GetFileNameWithoutExtension(specs[i].prefab));
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                inst.name = "Model_Mesh";
                NormalizeAndAssignMaterial(inst, mat, specs[i].h);

                CapsuleCollider col = root.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.75f, 0f);
                col.radius = 0.34f;
                col.height = 1.50f;

                results[i] = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/{specs[i].prefab}");
                Object.DestroyImmediate(root);
            }
            return results;
        }

        private static GameObject[] ImportAndBuildCloudPrefabs()
        {
            const string folder = ArtRoot + "/Models/Clouds";
            const string palPath = folder + "/Cloud_Albedo.png";
            string[] objs =
            {
                "Cloud_01_Compacta.obj", "Cloud_02_Alargada.obj", "Cloud_03_Cumulus.obj",
                "Cloud_04_Doble.obj", "Cloud_05_Pequena.obj", "Cloud_06_Asimetrica.obj"
            };

            ConfigurePaletteTexture(palPath);
            Material mat = CreateOrUpdateTexturedMat("Mat_LowPolyClouds_White", AssetDatabase.LoadAssetAtPath<Texture2D>(palPath), 256, compressedMipmaps: false, smoothness: 0.10f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.18f, 0.22f, 0.25f, 1f));
                EditorUtility.SetDirty(mat);
            }

            GameObject[] results = new GameObject[objs.Length];
            for (int i = 0; i < objs.Length; i++)
            {
                string objPath = $"{folder}/{objs[i]}";
                if (!File.Exists(objPath)) continue;
                ModelImporter mi = AssetImporter.GetAtPath(objPath) as ModelImporter;
                if (mi != null)
                {
                    mi.animationType = ModelImporterAnimationType.None;
                    mi.importAnimation = false;
                    mi.importNormals = ModelImporterNormals.Import;
                    mi.SaveAndReimport();
                }

                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
                string baseName = Path.GetFileNameWithoutExtension(objs[i]);
                GameObject root = new GameObject($"Prefab_{baseName}");
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                inst.name = "Model_Mesh";

                Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                    else combined.Encapsulate(r.bounds);
                }
                if (hasBounds && combined.size.x > 0.001f)
                {
                    float s = 1.50f / combined.size.x;
                    inst.transform.localScale = Vector3.one * s;
                    inst.transform.localPosition = new Vector3(0f, -combined.min.y * s, 0f);
                }

                results[i] = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/Prefab_{baseName}.prefab");
                Object.DestroyImmediate(root);
            }
            return results;
        }

        private static GameObject BuildProvisionalNimboPrefab()
        {
            const string prefabPath = PrefabsFolder + "/Prefab_Agent_Nimbo.prefab";
            Mesh ico = GetOrCreateFlatIcosahedronMesh();
            Material matOrange = GetMat("Nimbo_Orange", "#F28430", 0.12f, emissiveHex: "#4D1F05");
            Material matAmber  = GetMat("WarnAmber",    "#F29B30", 0.18f, emissiveHex: "#8A4608");
            Material matWhite  = GetMat("Nimbo_EyeWhite", "#FFFFFF", 0.10f);
            Material matDark   = GetMat("Nimbo_EyeDark", "#1F2937", 0.10f);

            GameObject root = new GameObject("Agent_Nimbo");
            CreateCustomMesh("Puff_Center", root.transform, ico, new Vector3(0f, 0.46f, 0f), new Vector3(0.58f, 0.46f, 0.46f), matOrange);
            CreateCustomMesh("Puff_Left",   root.transform, ico, new Vector3(-0.38f, 0.38f, 0f), new Vector3(0.38f, 0.34f, 0.36f), matOrange);
            CreateCustomMesh("Puff_Right",  root.transform, ico, new Vector3( 0.38f, 0.38f, 0f), new Vector3(0.38f, 0.34f, 0.36f), matOrange);
            CreateCustomMesh("Puff_Top",    root.transform, ico, new Vector3(-0.10f, 0.76f, 0f), new Vector3(0.34f, 0.30f, 0.30f), matOrange);
            CreateCustomMesh("Crystal_Ant", root.transform, ico, new Vector3( 0.14f, 0.86f, 0f), new Vector3(0.14f, 0.22f, 0.14f), matAmber);

            CreateSphere("Eye_L", root.transform, new Vector3(-0.16f, 0.49f, 0.38f), Vector3.one * 0.135f, matWhite);
            CreateSphere("Eye_R", root.transform, new Vector3( 0.16f, 0.49f, 0.38f), Vector3.one * 0.135f, matWhite);
            CreateSphere("Pupil_L", root.transform, new Vector3(-0.16f, 0.49f, 0.44f), Vector3.one * 0.075f, matDark);
            CreateSphere("Pupil_R", root.transform, new Vector3( 0.16f, 0.49f, 0.44f), Vector3.one * 0.075f, matDark);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static ChallengeDefinitionSO CreateCoreDataAssets(GameObject nimboPrefab)
        {
            AgentDefinitionSO nimbo = CreateOrLoadAsset<AgentDefinitionSO>("Assets/_Data/Agents/Agent_Nimbo.asset");
            nimbo.agentId = AgentId.Nimbo;
            nimbo.displayName = "Nimbo";
            nimbo.specialtySpanish = "Datos y procesamiento";
            nimbo.descriptionSpanish = "Pequeño Agente naranja experto en limpiar conjuntos de datos y detectar ruido.";
            nimbo.signatureColor = HexColor("#F28430");
            nimbo.nucleusPrefab = nimboPrefab;
            nimbo.skillNameSpanish = "Escaneo de Datos";
            EditorUtility.SetDirty(nimbo);

            IslandConfigSO plaza = CreateOrLoadAsset<IslandConfigSO>("Assets/_Data/World/Island_PlazaDeLaCiencia.asset");
            plaza.islandId = "plaza_de_la_ciencia";
            plaza.displayNameSpanish = "PLAZA DE LA CIENCIA";
            plaza.sceneName = "PlazaDeLaCiencia";
            plaza.sizePreset = IslandSizePreset.Large;
            plaza.biome = IslandBiome.ScienceHub;
            plaza.connectSouth = true;
            EditorUtility.SetDirty(plaza);

            IslandConfigSO aldea = CreateOrLoadAsset<IslandConfigSO>("Assets/_Data/World/Island_AldeaBrisa.asset");
            aldea.islandId = "aldea_brisa";
            aldea.displayNameSpanish = "ALDEA BRISA";
            aldea.sceneName = "AldeaBrisa";
            aldea.sizePreset = IslandSizePreset.Medium;
            aldea.biome = IslandBiome.Meadow;
            aldea.connectNorth = true;
            EditorUtility.SetDirty(aldea);

            ChallengeDefinitionSO ch = CreateOrLoadAsset<ChallengeDefinitionSO>("Assets/_Data/Challenges/Challenge_Nimbo_Crystals.asset");
            ch.challengeId = "nimbo_crystals_01";
            ch.titleSpanish = "Restaurar la terminal de datos";
            ch.instructionSpanish = "Selecciona únicamente los cristales naranjas para limpiar el conjunto de datos.";
            ch.recommendedAgent = AgentId.Nimbo;
            ch.affinityReward = 40;
            ch.experienceReward = 25;
            ch.completionFlagId = ActOneFlags.TerminalRestored;
            EditorUtility.SetDirty(ch);
            return ch;
        }

        // =========================================================================
        // 3) PLAZA DE LA CIENCIA (Active Startup Floating Island Hub — Index 0)
        // =========================================================================

        private static void BuildPlazaDeLaCienciaScene(
            Material skyMat, GameObject mitoPrefab, GameObject[] treePrefabs, GameObject[] cloudPrefabs, GameObject nimboPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(skyMat);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();
            Mesh torusMesh = GetOrCreateFlatTorusMesh("Mesh_FlatTorus_Orbit", 1.0f, 0.065f, 20, 6);
            Mesh gearMesh = GetOrCreateFlatGearMesh("Mesh_FlatGear_8T", 0.55f, 0.42f, 0.16f, 0.14f, 8);
            Mesh domeMesh = GetOrCreateFlatDomeMesh("Mesh_FlatObsDome", 1.35f, 12, 5);
            Mesh gableRoofMesh = GetOrCreateGableRoofMesh("Mesh_FlatGableRoof", 3.15f, 1.35f, 2.75f);
            (Mesh grassTop, Mesh cliffUpper, Mesh cliffMid, Mesh cliffDeep, Vector2[] walkablePoly) = GetOrCreateFloatingIslandMeshes("Plaza", 9.45f, 10.65f);

            Material matGrassTop    = GetMat("GrassTop",    "#A4D43B", 0.08f);
            Material matDirtUpper   = GetMat("DirtUpper",   "#875E42", 0.05f);
            Material matDirtMid     = GetMat("DirtMid",     "#694530", 0.05f);
            Material matDirtDeep    = GetMat("DirtDeep",    "#4C3122", 0.05f);
            Material matStoneLight  = GetMat("StoneLight",  "#C4BEB5", 0.07f);
            Material matStoneMid    = GetMat("StoneMid",    "#9B9794", 0.07f);
            Material matStoneDark   = GetMat("StoneDark",   "#6F727A", 0.08f);
            Material matSandPath    = GetMat("SandPath",    "#F2CE82", 0.06f);
            Material matWallCream   = GetMat("WallCream",   "#F0D6A8", 0.06f);
            Material matWallWood    = GetMat("WallWood",    "#C99B68", 0.08f);
            Material matWoodDark    = GetMat("WoodDark",    "#8B5634", 0.08f);
            Material matRoofCoral   = GetMat("RoofCoral",   "#E87643", 0.10f);
            Material matRoofPurple  = GetMat("RoofPurple",  "#B85AB6", 0.10f);
            Material matRoofPeach   = GetMat("RoofPeach",   "#EB9A54", 0.10f);
            Material matLabGreen    = GetMat("LabGreen",    "#6AA154", 0.09f);
            Material matLabWall     = GetMat("LabWall",     "#DCE2D4", 0.06f);
            Material matWhiteDome   = GetMat("WhiteDome",   "#EEF2F5", 0.12f);
            Material matSilver      = GetMat("SilverMetal", "#B4BFC8", 0.35f, 0.35f);
            Material matDarkMetal   = GetMat("DarkMetal",   "#4A545E", 0.25f, 0.25f);
            Material matBrass       = GetMat("BrassGold",   "#D9A648", 0.28f, 0.25f);
            Material matAtomRed     = GetMat("AtomRed",     "#DE4735", 0.18f, 0f, "#8C2016");
            Material matWaterCyan   = GetMat("WaterCyan",   "#36D6FF", 0.25f, 0f, "#1EA6D9");
            Material matPortalGlow  = GetMat("PortalGlow",  "#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matPotionPink  = GetMat("PotionPink",  "#E356CC", 0.20f, 0f, "#A62890");
            Material matPotionGreen = GetMat("PotionGreen", "#5BE64C", 0.20f, 0f, "#2EA825");
            Material matWindowBlue  = GetMat("WindowBlue",  "#4282A8", 0.25f);
            Material matBushMid     = GetMat("BushMid",     "#67A330", 0.08f);
            Material matBushDark    = GetMat("BushDark",    "#477D26", 0.08f);
            Material matGlass       = GetTransparentMat("GreenhouseGlass", new Color(0.75f, 0.96f, 0.95f, 0.42f));
            Material matHoloBlue    = GetTransparentMat("HoloScreen",      new Color(0.36f, 0.88f, 1.00f, 0.62f), "#28B8E8");

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            GameObject islandRoot = new GameObject("FloatingIsland_Terrain");
            islandRoot.transform.SetParent(worldRoot.transform, false);
            CreateCustomMesh("Island_GrassTop",   islandRoot.transform, grassTop,   Vector3.zero, Vector3.one, matGrassTop);
            CreateCustomMesh("Island_CliffUpper", islandRoot.transform, cliffUpper, Vector3.zero, Vector3.one, matDirtUpper);
            CreateCustomMesh("Island_CliffMid",   islandRoot.transform, cliffMid,   Vector3.zero, Vector3.one, matDirtMid);
            CreateCustomMesh("Island_CliffDeep",  islandRoot.transform, cliffDeep,  Vector3.zero, Vector3.one, matDirtDeep);

            BuildPlazaPaths(worldRoot.transform, matStoneLight, matStoneMid, matSandPath);
            BuildMeadowGroundDetails(worldRoot.transform, icoMesh, isPlaza: true);
            BuildIslandCliffAndEdgeDetails(worldRoot.transform, icoMesh, 9.45f, matDirtUpper, matDirtMid, matBushMid, matBushDark, matPortalGlow);

            BuildAtomFountain(worldRoot.transform, new Vector3(0f, 0f, 0.25f), torusMesh, matStoneLight, matStoneMid, matWaterCyan, matSilver, matAtomRed);
            BuildObservatory(worldRoot.transform, new Vector3(-4.2f, 0f, 3.25f), 138f, domeMesh, matWallCream, matRoofCoral, matWoodDark, matWhiteDome, matDarkMetal, matSilver, matWindowBlue, matStoneMid);
            BuildGearsWorkshop(worldRoot.transform, new Vector3(2.65f, 0f, 4.65f), -150f, gableRoofMesh, gearMesh, matWallWood, matWoodDark, matRoofPurple, matRoofPeach, matBrass, matStoneDark, matWindowBlue);
            BuildLabAndGreenhouse(worldRoot.transform, new Vector3(5.35f, 0f, 0.15f), -102f, icoMesh, matLabWall, matLabGreen, matStoneMid, matWhiteDome, matPotionPink, matPotionGreen, matGlass, matBushMid);

            // Interactive Doors & Return Spawns for all 3 Plaza de la Ciencia buildings!
            BuildDoorStepTrigger(worldRoot.transform, "Door_Observatorio", new Vector3(-3.08f, 0f, 2.02f), 138f, matRoofCoral,
                "[A] Entrar al Observatorio de Datos", "Interior_Observatorio", InteriorObservatorioPath, "default", "plaza_visited_observatorio");
            CreateSpawnMarker(worldRoot.transform, "Spawn_FromObservatorio", new Vector3(-2.62f, 0f, 1.54f), 138f, "from_observatorio");

            BuildDoorStepTrigger(worldRoot.transform, "Door_Taller", new Vector3(1.86f, 0f, 3.28f), -150f, matRoofPeach,
                "[A] Entrar al Taller de Ingeniería", "Interior_Taller", InteriorTallerPath, "default", "plaza_visited_taller");
            CreateSpawnMarker(worldRoot.transform, "Spawn_FromTaller", new Vector3(1.52f, 0f, 2.72f), -150f, "from_taller");

            BuildDoorStepTrigger(worldRoot.transform, "Door_Invernadero", new Vector3(3.86f, 0f, -0.16f), -102f, matLabGreen,
                "[A] Entrar al Laboratorio-Invernadero", "Interior_Invernadero", InteriorInvernaderoPath, "default", "plaza_visited_invernadero");
            CreateSpawnMarker(worldRoot.transform, "Spawn_FromInvernadero", new Vector3(3.28f, 0f, -0.28f), -102f, "from_invernadero");

            BuildArmillarySphere(worldRoot.transform, new Vector3(-5.75f, 0f, 1.05f), torusMesh, matStoneMid, matBrass);
            BuildNewtonsCradle(worldRoot.transform, new Vector3(-4.55f, 0f, -1.95f), 34f, matWoodDark, matSilver, matDarkMetal);
            BuildHologramKiosk(worldRoot.transform, new Vector3(1.35f, 0f, -4.15f), -22f, matStoneMid, matStoneDark, matWaterCyan, matHoloBlue, matBushMid);
            BuildPortalAndBridge(worldRoot.transform, new Vector3(5.85f, 0f, -5.65f), 135f, matStoneLight, matStoneDark, matPortalGlow, matWoodDark, matWallWood,
                "[A] Viajar a Aldea Brisa", "AldeaBrisa", AldeaScenePath, "from_plaza");
            CreateSpawnMarker(worldRoot.transform, "Spawn_FromAldea", new Vector3(4.15f, 0f, -4.05f), -45f);
            PlaceCloud(GetPrefab(cloudPrefabs, 2), worldRoot.transform, "Cloud_BridgeLanding", new Vector3(9.85f, -1.65f, -9.65f), 25f, 2.45f, 0.12f, 0.55f, 0.06f, 0.5f);
            BuildScannableCrystalCluster(worldRoot.transform, "ScanNode_PlazaLab", new Vector3(4.15f, 0f, -2.05f), icoMesh, matStoneDark, matPortalGlow,
                "scan_node_plaza_01", "¡Nimbo detectó un Cristal Resonante junto al Invernadero! (+2 Cristales, +15 Afinidad)");

            BuildParkBench(worldRoot.transform, new Vector3(-2.65f, 0f, 1.25f),  128f, matWoodDark, matDarkMetal);
            BuildParkBench(worldRoot.transform, new Vector3(-0.65f, 0f, 3.35f),  176f, matWoodDark, matDarkMetal);
            BuildParkBench(worldRoot.transform, new Vector3( 3.15f, 0f, 2.05f), -122f, matWoodDark, matDarkMetal);

            // Plaza lanterns, decorative brass bollards, flower planters & wooden cliff fences
            Material matLanternGlow = GetMat("LanternGlow", "#FFBE48", 0.20f, 0f, "#E08A1E");
            BuildLanternPost(worldRoot.transform, new Vector3(-2.15f, 0f, -0.95f),  35f, matWoodDark, matDarkMetal, matLanternGlow);
            BuildLanternPost(worldRoot.transform, new Vector3( 2.25f, 0f, -1.05f), -35f, matWoodDark, matDarkMetal, matLanternGlow);
            BuildLanternPost(worldRoot.transform, new Vector3( 4.65f, 0f, -3.75f), 135f, matWoodDark, matDarkMetal, matLanternGlow);
            BuildLanternPost(worldRoot.transform, new Vector3(-0.95f, 0f, -4.95f),  15f, matWoodDark, matDarkMetal, matLanternGlow);
            BuildFlowerPlanter(worldRoot.transform, new Vector3(-1.55f, 0f,  2.85f), -42f, matWoodDark, matBushMid, matRoofCoral, matPotionPink);
            BuildFlowerPlanter(worldRoot.transform, new Vector3( 2.95f, 0f, -1.35f),  18f, matWoodDark, matBushMid, matLanternGlow, matWaterCyan);
            BuildFlowerPlanter(worldRoot.transform, new Vector3(-3.85f, 0f, -0.35f),  65f, matWoodDark, matBushMid, matRoofPurple, matLanternGlow);
            BuildCrateAndBarrelSet(worldRoot.transform, new Vector3( 4.25f, 0f,  3.85f), -25f, matWallWood, matWoodDark, matDarkMetal);
            BuildWoodenFence(worldRoot.transform, new Vector3(-2.95f, 0f, -6.35f), 12f, 2, matWoodDark);
            BuildWoodenFence(worldRoot.transform, new Vector3( 6.85f, 0f,  2.55f), 98f, 2, matWoodDark);

            GameObject natureRoot = new GameObject("Nature_Plaza");
            natureRoot.transform.SetParent(worldRoot.transform, false);
            (Vector3 p, float y, float s)[] pines =
            {
                (new Vector3(-6.75f, 0f,  1.85f),  15f, 1.02f),
                (new Vector3(-6.70f, 0f, -0.55f), -28f, 0.96f),
                (new Vector3(-1.95f, 0f,  6.20f),  40f, 1.06f),
                (new Vector3(-0.15f, 0f,  6.60f), -14f, 1.00f),
                (new Vector3( 5.65f, 0f,  4.10f),  24f, 0.98f),
                (new Vector3(-5.15f, 0f,  5.05f), -42f, 0.88f)
            };
            GameObject pine = GetPrefab(treePrefabs, 2);
            for (int i = 0; i < pines.Length; i++) PlacePrefab(pine, natureRoot.transform, $"Pine_{i + 1}", pines[i].p, pines[i].y, pines[i].s);

            Vector3[] bushes = { new(-6.15f,0,-2.55f), new(-5.55f,0,-3.15f), new(-0.55f,0,4.85f), new(0.85f,0,4.35f), new(3.95f,0,3.25f), new(-2.35f,0,4.85f) };
            for (int i = 0; i < bushes.Length; i++) BuildFacetedBush(natureRoot.transform, bushes[i], icoMesh, i % 2 == 0 ? matBushMid : matBushDark, 0.55f + (i % 2) * 0.14f, true);
            BuildFacetedRock(natureRoot.transform, new Vector3(0.75f, 0f, -6.15f), 0.72f, icoMesh, matStoneMid);

            PlaceSkyCloudsRing(cloudPrefabs);
            // Closer default diorama camera (16.8m instead of 26.5m) centered on the active plaza!
            SetupIslandSystems("PLAZA DE LA CIENCIA", walkablePoly, worldRoot.transform, new Vector3(-2.15f, 0f, -2.55f), 42f,
                new Vector3(0f, -0.95f, 0f), 37f, 16.8f, mitoPrefab, nimboPrefab);

            EditorSceneManager.SaveScene(scene, PlazaScenePath);
            Debug.Log("[Perceptron] PlazaDeLaCiencia.unity built.");
        }

        // =========================================================================
        // 4) ALDEA BRISA (Floating Island Starter Village — Act I — Index 0)
        // =========================================================================

        private static void BuildAldeaBrisaScene(
            Material skyMat,
            GameObject mitoPrefab,
            GameObject housePrefab,
            GameObject[] treePrefabs,
            GameObject[] cloudPrefabs,
            GameObject nimboPrefab,
            ChallengeDefinitionSO nimboChallenge)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(skyMat);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();
            (Mesh grassTop, Mesh cliffUpper, Mesh cliffMid, Mesh cliffDeep, Vector2[] walkablePoly) = GetOrCreateFloatingIslandMeshes("AldeaBrisa", 8.85f, 9.60f);

            Material matGrassTop   = GetMat("GrassTop",   "#A4D43B", 0.08f);
            Material matDirtUpper  = GetMat("DirtUpper",  "#875E42", 0.05f);
            Material matDirtMid    = GetMat("DirtMid",    "#694530", 0.05f);
            Material matDirtDeep   = GetMat("DirtDeep",   "#4C3122", 0.05f);
            Material matSandPath   = GetMat("SandPath",   "#F2CE82", 0.06f);
            Material matSandTrim   = GetMat("SandTrim",   "#DDA95B", 0.06f);
            Material matStoneLight = GetMat("StoneLight", "#C4BEB5", 0.07f);
            Material matStoneMid   = GetMat("StoneMid",   "#9B9794", 0.07f);
            Material matStoneDark  = GetMat("StoneDark",  "#6F727A", 0.08f);
            Material matPortalGlow = GetMat("PortalGlow", "#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matHoloBlue   = GetTransparentMat("HoloScreen", new Color(0.36f, 0.88f, 1.00f, 0.62f), "#28B8E8");
            Material matWoodDark   = GetMat("WoodDark",   "#8B5634", 0.08f);
            Material matWallWood   = GetMat("WallWood",   "#C99B68", 0.08f);
            Material matDarkMetal  = GetMat("DarkMetal",  "#4A545E", 0.25f, 0.25f);
            Material matLumaCoat   = GetMat("LumaCoat",   "#EEF4F8", 0.08f);
            Material matLumaTeal   = GetMat("LumaTeal",   "#2A92A8", 0.10f);
            Material matSkin       = GetMat("NpcSkin",    "#F4C7A1", 0.08f);
            Material matWarnAmber  = GetMat("WarnAmber",  "#F29B30", 0.15f, 0f, "#8A4608");
            Material matLantern    = GetMat("LanternGlow","#FFBE48", 0.20f, 0f, "#E08A1E");
            Material matRoofCoral  = GetMat("RoofCoral",  "#E87643", 0.10f);
            Material matPotionPink = GetMat("PotionPink", "#E356CC", 0.20f, 0f, "#A62890");
            Material matBushMid    = GetMat("BushMid",    "#67A330", 0.08f);
            Material matBushDark   = GetMat("BushDark",   "#477D26", 0.08f);

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            GameObject islandRoot = new GameObject("FloatingIsland_Terrain");
            islandRoot.transform.SetParent(worldRoot.transform, false);
            CreateCustomMesh("Island_GrassTop",   islandRoot.transform, grassTop,   Vector3.zero, Vector3.one, matGrassTop);
            CreateCustomMesh("Island_CliffUpper", islandRoot.transform, cliffUpper, Vector3.zero, Vector3.one, matDirtUpper);
            CreateCustomMesh("Island_CliffMid",   islandRoot.transform, cliffMid,   Vector3.zero, Vector3.one, matDirtMid);
            CreateCustomMesh("Island_CliffDeep",  islandRoot.transform, cliffDeep,  Vector3.zero, Vector3.one, matDirtDeep);

            // Rich layered meadow patches, 3D grass blades, cliff outcrops/vines/islets & cobblestone paths!
            BuildMeadowGroundDetails(worldRoot.transform, icoMesh, isPlaza: false);
            BuildIslandCliffAndEdgeDetails(worldRoot.transform, icoMesh, 8.85f, matDirtUpper, matDirtMid, matBushMid, matBushDark, matWarnAmber);

            GameObject villageGround = new GameObject("Village_GroundPaths");
            villageGround.transform.SetParent(worldRoot.transform, false);
            CreateBox("Path_BorderNS", villageGround.transform, new Vector3(0f, 0.016f, 0.2f), new Vector3(2.22f, 0.020f, 11.4f), matSandTrim, false);
            CreateBox("Path_CrossNS",  villageGround.transform, new Vector3(0f, 0.024f, 0.2f), new Vector3(1.88f, 0.022f, 11.1f), matSandPath, false);
            CreateBox("Path_BorderEW", villageGround.transform, new Vector3(0f, 0.016f, -0.5f), new Vector3(11.3f, 0.020f, 2.20f), matSandTrim, false);
            CreateBox("Path_CrossEW",  villageGround.transform, new Vector3(0f, 0.024f, -0.5f), new Vector3(10.9f, 0.022f, 1.86f), matSandPath, false);

            // Stone curbstones & flagstones embedded along village paths
            for (int c = -4; c <= 4; c++)
            {
                if (Mathf.Abs(c) <= 1) continue;
                CreateBox($"CurbNS_L_{c}", villageGround.transform, new Vector3(-1.06f, 0.035f, c * 1.15f), new Vector3(0.18f, 0.04f, 0.68f), c % 2 == 0 ? matStoneLight : matStoneMid, false);
                CreateBox($"CurbNS_R_{c}", villageGround.transform, new Vector3( 1.06f, 0.035f, c * 1.15f), new Vector3(0.18f, 0.04f, 0.68f), c % 2 == 0 ? matStoneMid : matStoneLight, false);
                CreateBox($"CurbEW_N_{c}", villageGround.transform, new Vector3(c * 1.15f, 0.035f,  0.54f), new Vector3(0.68f, 0.04f, 0.18f), c % 2 == 0 ? matStoneLight : matStoneMid, false);
                CreateBox($"CurbEW_S_{c}", villageGround.transform, new Vector3(c * 1.15f, 0.035f, -1.54f), new Vector3(0.68f, 0.04f, 0.18f), c % 2 == 0 ? matStoneMid : matStoneLight, false);
            }

            // Sparkling Crystal Spring Pond + Village Wind-Vane Tower + Signpost!
            BuildCrystalSpringPond(worldRoot.transform, new Vector3(3.45f, 0f, 3.20f), icoMesh, matStoneLight, matStoneMid, GetMat("WaterCyan", "#36D6FF", 0.25f, 0f, "#1EA6D9"), matBushMid, matPotionPink);
            BuildVillageWindTower(worldRoot.transform, new Vector3(-4.85f, 0f, -0.35f), 28f, matWoodDark, matWallWood, GetMat("WhiteDome", "#EEF2F5", 0.10f), matPortalGlow);
            BuildVillageSignpost(worldRoot.transform, new Vector3(1.42f, 0f, 0.72f), -25f, matWoodDark, matWallWood);

            // Central stone mosaic plaza with compass inlay
            CreateCylinder("Square_OuterRing", villageGround.transform, new Vector3(0f, 0.022f, -0.5f), new Vector3(4.95f, 0.022f, 4.95f), matStoneDark, false);
            CreateCylinder("Square_MainDisk",  villageGround.transform, new Vector3(0f, 0.030f, -0.5f), new Vector3(4.55f, 0.022f, 4.55f), matStoneLight, false);
            CreateCylinder("Square_InnerRing", villageGround.transform, new Vector3(0f, 0.036f, -0.5f), new Vector3(2.85f, 0.020f, 2.85f), matStoneMid, false);
            CreateBox("Compass_NS", villageGround.transform, new Vector3(0f, 0.039f, -0.5f), new Vector3(0.32f, 0.018f, 4.10f), matSandPath, false);
            CreateBox("Compass_EW", villageGround.transform, new Vector3(0f, 0.039f, -0.5f), new Vector3(4.10f, 0.018f, 0.32f), matSandPath, false);

            // Stepping stone trails to Mito's House, Luma's Lab, Nimbo's clearing, and North Portal
            BuildCobblestoneTrail(villageGround.transform, new Vector3(-0.9f, 0f, -0.1f), new Vector3(-2.65f, 0f, 1.05f), 5, matStoneLight, matStoneMid);
            BuildCobblestoneTrail(villageGround.transform, new Vector3( 0.9f, 0f, -0.9f), new Vector3( 2.45f, 0f, -2.15f), 5, matStoneLight, matStoneMid);
            BuildCobblestoneTrail(villageGround.transform, new Vector3(-1.8f, 0f, -1.1f), new Vector3(-3.95f, 0f, -2.65f), 5, matStoneLight, matStoneMid);
            BuildCobblestoneTrail(villageGround.transform, new Vector3( 0f,   0f,  1.8f), new Vector3( 0f,    0f,  5.25f), 6, matStoneLight, matStoneMid);

            // Mito's House & Dra. Luma's Lab (scaled 3.45m tall to match 1.5x Mito!)
            PlacePrefab(housePrefab, worldRoot.transform, "House_Mito",    new Vector3(-4.05f, 0f,  2.35f), -135f, 1f);
            PlacePrefab(housePrefab, worldRoot.transform, "House_DraLuma", new Vector3( 3.85f, 0f, -3.45f),  -45f, 1f);

            BuildDoorStepTrigger(worldRoot.transform, "Door_CasaMito", new Vector3(-2.65f, 0f, 1.05f), 135f, matSandPath,
                "[A] Entrar a Casa de Mito", "Interior_CasaMito", InteriorCasaMitoPath, "default", ActOneFlags.VisitedMitoHouse);
            CreateSpawnMarker(worldRoot.transform, "Spawn_FromCasaMito", new Vector3(-2.15f, 0f, 0.65f), 135f, "from_casa_mito");

            BuildDoorStepTrigger(worldRoot.transform, "Door_LabLuma", new Vector3(2.45f, 0f, -2.15f), -45f, matStoneLight,
                "[A] Entrar al Laboratorio de Luma", "Interior_LabLuma", InteriorLabLumaPath, "default", ActOneFlags.VisitedLumaLab);
            CreateSpawnMarker(worldRoot.transform, "Spawn_FromLabLuma", new Vector3(1.95f, 0f, -1.65f), -45f, "from_lab_luma");
            CreateSpawnMarker(worldRoot.transform, "Spawn_FromPlaza", new Vector3(0f, 0f, 4.35f), 180f, "from_plaza");

            // Central Broken Data Terminal (detailed pedestal + antenna + console!)
            GameObject term = new GameObject("Terminal_AldeaBrisa");
            term.transform.SetParent(worldRoot.transform, false);
            term.transform.localPosition = new Vector3(0f, 0f, -0.5f);
            CreateCylinder("Term_Plinth", term.transform, new Vector3(0f, 0.08f, 0f), new Vector3(1.65f, 0.08f, 1.65f), matStoneDark, false);
            CreateBox("Term_Base",   term.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.18f, 0.96f, 0.86f), matStoneDark, false);
            CreateBox("Term_Desk",   term.transform, new Vector3(0f, 0.96f, 0.28f), new Vector3(1.06f, 0.10f, 0.42f), matDarkMetal, false, Quaternion.Euler(18f, 0f, 0f));
            GameObject termScreen = CreateBox("Term_Screen", term.transform, new Vector3(0f, 1.42f, -0.05f), new Vector3(1.38f, 0.86f, 0.18f), matWarnAmber, false, Quaternion.Euler(-8f, 0f, 0f));
            CreateCylinder("Term_Antenna", term.transform, new Vector3(0.48f, 2.05f, -0.10f), new Vector3(0.07f, 0.42f, 0.07f), matDarkMetal, false);
            CreateSphere("Term_Beacon",    term.transform, new Vector3(0.48f, 2.50f, -0.10f), Vector3.one * 0.18f, matWarnAmber);
            BoxCollider tCol = term.AddComponent<BoxCollider>();
            tCol.center = new Vector3(0f, 1.0f, 0f); tCol.size = new Vector3(1.40f, 2.0f, 1.05f);
            term.AddComponent<SteamTerminalInteractable>().Configure(
                nimboChallenge, termScreen.GetComponent<Renderer>(), matWarnAmber, matHoloBlue, practiceMode: false, radius: 2.85f, promptHeight: 2.65f);

            // NPC: Dra. Luma (scaled 1.5x to ~1.72m with lab coat collar, sleeves, hair bun & data tablet!)
            GameObject luma = new GameObject("NPC_DraLuma");
            luma.transform.SetParent(worldRoot.transform, false);
            luma.transform.localPosition = new Vector3(1.55f, 0f, -2.55f);
            luma.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
            CreateCylinder("Luma_Legs",   luma.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.38f, 0.34f, 0.38f), matDarkMetal, false);
            CreateCylinder("Luma_Coat",   luma.transform, new Vector3(0f, 0.82f, 0f), new Vector3(0.68f, 0.54f, 0.62f), matLumaCoat, false);
            CreateBox("Luma_Shirt",       luma.transform, new Vector3(0f, 0.96f, 0.26f), new Vector3(0.28f, 0.46f, 0.12f), matLumaTeal, false);
            CreateSphere("Luma_Head",     luma.transform, new Vector3(0f, 1.48f, 0f), Vector3.one * 0.56f, matSkin);
            CreateSphere("Luma_Hair",     luma.transform, new Vector3(0f, 1.60f, -0.06f), new Vector3(0.62f, 0.46f, 0.62f), matLumaTeal);
            CreateSphere("Luma_Bun",      luma.transform, new Vector3(0f, 1.76f, -0.28f), Vector3.one * 0.26f, matLumaTeal);
            CreateBox("Luma_Tablet",      luma.transform, new Vector3(0.36f, 0.98f, 0.30f), new Vector3(0.28f, 0.36f, 0.05f), matHoloBlue, false, Quaternion.Euler(28f, -18f, 0f));
            CapsuleCollider lCol = luma.AddComponent<CapsuleCollider>();
            lCol.center = new Vector3(0f, 0.90f, 0f); lCol.radius = 0.48f; lCol.height = 1.80f;
            luma.AddComponent<ActOneNpcDialogueInteractable>().Configure(ActOneSpeakerRole.DraLuma, "[A] Hablar con Dra. Luma", 2.85f, 2.45f);

            // Village cozy details: Lanterns, flower planters, wooden fences, crates & barrels, park bench!
            BuildLanternPost(worldRoot.transform, new Vector3(-2.15f, 0f,  1.95f), 135f, matWoodDark, matDarkMetal, matLantern);
            BuildLanternPost(worldRoot.transform, new Vector3( 1.85f, 0f,  1.25f), -90f, matWoodDark, matDarkMetal, matLantern);
            BuildLanternPost(worldRoot.transform, new Vector3(-1.65f, 0f,  4.85f),   0f, matWoodDark, matDarkMetal, matLantern);
            BuildFlowerPlanter(worldRoot.transform, new Vector3(-4.85f, 0f, 0.65f),  45f, matWoodDark, matBushMid, matRoofCoral, matLantern);
            BuildFlowerPlanter(worldRoot.transform, new Vector3( 4.65f, 0f,-1.85f), -45f, matWoodDark, matBushMid, matPotionPink, matPortalGlow);
            BuildCrateAndBarrelSet(worldRoot.transform, new Vector3(-2.65f, 0f, 3.65f), 22f, matWallWood, matWoodDark, matDarkMetal);
            BuildCrateAndBarrelSet(worldRoot.transform, new Vector3( 4.85f, 0f,-4.25f),-35f, matWallWood, matWoodDark, matDarkMetal);
            BuildWoodenFence(worldRoot.transform, new Vector3(-5.35f, 0f,  2.85f),  72f, 2, matWoodDark);
            BuildWoodenFence(worldRoot.transform, new Vector3( 2.85f, 0f,  4.85f), -24f, 2, matWoodDark);
            BuildParkBench(worldRoot.transform, new Vector3(-1.95f, 0f, -2.55f), 38f, matWoodDark, matDarkMetal);

            // Wild Nimbo waiting to be rescued! (Acquires Nimbo -> follows Mito everywhere & persists across reloads!)
            if (nimboPrefab != null)
            {
                GameObject nimboSpot = (GameObject)PrefabUtility.InstantiatePrefab(nimboPrefab, worldRoot.transform);
                nimboSpot.name = "AgentPickup_Nimbo";
                nimboSpot.transform.localPosition = new Vector3(-4.2f, 0.35f, -2.8f);
                CapsuleCollider nCol = nimboSpot.AddComponent<CapsuleCollider>();
                nCol.radius = 0.65f; nCol.height = 1.4f;
                AgentRescueInteractable rescue = nimboSpot.AddComponent<AgentRescueInteractable>();
                rescue.Configure(AgentId.Nimbo, "NIMBO", "[A] Ayudar a Nimbo", new[]
                {
                    "¡Bip-bup! Soy Nimbo, un Agente de Datos. La Tormenta de Ruido mezcló mis cristales.",
                    "¡Gracias por estabilizarme, Mito! Vayamos juntos a reparar la terminal central o pulsa [Gatillo Der.] para escanear datos."
                }, radius: 2.75f);
            }

            // Scannable Data Nodes for Nimbo's Right-Trigger skill!
            BuildScannableCrystalCluster(worldRoot.transform, "ScanNode_WestWoods", new Vector3(-5.05f, 0f, -4.35f), icoMesh, matStoneDark, matWarnAmber,
                "scan_node_aldea_west", "¡Nimbo detectó Cristales Resonantes ocultos junto al bosque del oeste! (+2 Cristales, +15 Afinidad)");
            BuildScannableCrystalCluster(worldRoot.transform, "ScanNode_EastMeadow", new Vector3(4.55f, 0f, 1.85f), icoMesh, matStoneDark, matWarnAmber,
                "scan_node_aldea_east", "¡Nimbo descubrió un depósito limpio de Cristales de Brisa! (+2 Cristales, +15 Afinidad)");

            // North Portal to Plaza de la Ciencia (gated until Terminal is restored!)
            BuildPortalAndBridge(worldRoot.transform, new Vector3(0f, 0f, 6.2f), 0f, matStoneLight, matStoneDark, matPortalGlow, matWoodDark, matWallWood,
                "[A] Viajar a Plaza de la Ciencia", "PlazaDeLaCiencia", PlazaScenePath, "from_aldea", ActOneFlags.TerminalRestored);
            PlaceCloud(GetPrefab(cloudPrefabs, 2), worldRoot.transform, "Cloud_BridgeNorth", new Vector3(0f, -1.6f, 11.4f), 0f, 2.35f, 0.12f, 0.55f, 0.06f, 0.4f);

            // All 4 imported LowPolyTrees around Aldea Brisa!
            GameObject natureRoot = new GameObject("Nature_AldeaBrisa");
            natureRoot.transform.SetParent(worldRoot.transform, false);
            (Vector3 p, int idx, float y, float s)[] trees =
            {
                (new Vector3(-6.2f, 0f, -1.5f), 0,  20f, 1.0f),
                (new Vector3(-5.8f, 0f,  4.2f), 2, -15f, 1.0f),
                (new Vector3(-3.0f, 0f,  6.2f), 1,  35f, 0.95f),
                (new Vector3( 3.2f, 0f,  6.0f), 3, -25f, 1.0f),
                (new Vector3( 6.0f, 0f,  1.8f), 0,  45f, 0.95f),
                (new Vector3( 5.8f, 0f, -1.2f), 2, -30f, 0.92f),
                (new Vector3(-3.8f, 0f, -5.8f), 1,  12f, 0.96f),
                (new Vector3( 2.4f, 0f, -6.2f), 2, -40f, 0.90f)
            };
            for (int i = 0; i < trees.Length; i++) PlacePrefab(GetPrefab(treePrefabs, trees[i].idx), natureRoot.transform, $"Tree_{i + 1}", trees[i].p, trees[i].y, trees[i].s);
            BuildFacetedBush(natureRoot.transform, new Vector3(-2.4f, 0f, -4.6f), icoMesh, matBushMid, 0.65f, true);
            BuildFacetedBush(natureRoot.transform, new Vector3( 5.4f, 0f, -0.1f), icoMesh, matBushDark, 0.58f, true);
            BuildFacetedRock(natureRoot.transform, new Vector3(4.5f, 0f, 3.6f), 0.78f, icoMesh, matStoneLight);

            PlaceSkyCloudsRing(cloudPrefabs);
            // Closer default camera (15.5m instead of 25m) centered right on Aldea Brisa!
            SetupIslandSystems("ALDEA BRISA", walkablePoly, worldRoot.transform, new Vector3(-2.15f, 0f, 0.65f), 135f,
                new Vector3(0f, -0.85f, 0f), 37f, 15.5f, mitoPrefab, nimboPrefab);

            EditorSceneManager.SaveScene(scene, AldeaScenePath);
            Debug.Log("[Perceptron] AldeaBrisa.unity built.");
        }

        // =========================================================================
        // 5) INDEPENDENT INTERIOR DIORAMAS (Casa de Mito & Lab de Dra. Luma)
        // =========================================================================

        private static void BuildInteriorCasaMitoScene(GameObject mitoPrefab, GameObject nimboPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(null);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();
            Mesh torusMesh = GetOrCreateFlatTorusMesh("Mesh_FlatTorus_Orbit", 1.0f, 0.065f, 20, 6);

            Material matWoodOak   = GetMat("WallWood",   "#C99B68", 0.08f);
            Material matWoodHoney = GetMat("WoodHoney",  "#B68552", 0.08f);
            Material matWoodDark  = GetMat("WoodDark",   "#8B5634", 0.08f);
            Material matWallCream = GetMat("WallCream",  "#F0D6A8", 0.06f);
            Material matStoneLight= GetMat("StoneLight", "#C4BEB5", 0.07f);
            Material matStoneMid  = GetMat("StoneMid",   "#9B9794", 0.07f);
            Material matStoneDark = GetMat("StoneDark",  "#6F727A", 0.08f);
            Material matDarkMetal = GetMat("DarkMetal",  "#4A545E", 0.25f, 0.25f);
            Material matRugTeal   = GetMat("LumaTeal",   "#2A92A8", 0.08f);
            Material matBedCoral  = GetMat("RoofCoral",  "#E87643", 0.09f);
            Material matPillow    = GetMat("WhiteDome",  "#EEF2F5", 0.08f);
            Material matNoteGlow  = GetMat("WarnAmber",  "#F29B30", 0.15f, 0f, "#8A4608");
            Material matLantern   = GetMat("LanternGlow","#FFBE48", 0.20f, 0f, "#E08A1E");
            Material matPortal    = GetMat("PortalGlow", "#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matHoloBlue  = GetTransparentMat("HoloScreen", new Color(0.36f, 0.88f, 1.00f, 0.62f), "#28B8E8");
            Material matSunbeam   = GetTransparentMat("SunbeamGlow", new Color(1.00f, 0.94f, 0.72f, 0.16f), "#FFE89A");
            Material matWindowSky = GetMat("WindowSky",  "#74D2E8", 0.20f, 0f, "#2F96B5");
            Material matGrassTop  = GetMat("GrassTop",   "#A4D43B", 0.08f);
            Material matBushMid   = GetMat("BushMid",    "#67A330", 0.08f);
            Material matBrass     = GetMat("BrassGold",  "#D9A648", 0.28f, 0.25f);
            Material matPurple    = GetMat("RoofPurple", "#B85AB6", 0.10f);
            Material matAtomRed   = GetMat("AtomRed",    "#DE4735", 0.16f, 0f, "#8C2016");

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            BuildDetailedRoomShell(worldRoot.transform, 9.6f, 8.2f, matWoodOak, matWoodHoney, matWoodDark, matWallCream, matWindowSky, checkeredTiles: false, curtainMat: matBedCoral, sunbeamMat: matSunbeam);

            // Multi-ring woven rug + stitched border in center of room
            CreateCylinder("Rug_Fringe", worldRoot.transform, new Vector3(-0.15f, 0.016f, 0.20f), new Vector3(4.15f, 0.014f, 3.15f), matWoodHoney, false);
            CreateCylinder("Rug_Outer",  worldRoot.transform, new Vector3(-0.15f, 0.021f, 0.20f), new Vector3(3.90f, 0.016f, 2.95f), matBedCoral, false);
            CreateCylinder("Rug_Middle", worldRoot.transform, new Vector3(-0.15f, 0.027f, 0.20f), new Vector3(3.35f, 0.016f, 2.48f), matWallCream, false);
            CreateCylinder("Rug_Inner",  worldRoot.transform, new Vector3(-0.15f, 0.033f, 0.20f), new Vector3(2.80f, 0.016f, 1.98f), matRugTeal, false);

            // 1) Mito's Four-Poster Cozy Bed + Quilted Blanket + Nightstand & Clock (top-left corner)
            GameObject bed = new GameObject("Prop_MitoBed");
            bed.transform.SetParent(worldRoot.transform, false);
            bed.transform.localPosition = new Vector3(-3.25f, 0f, 2.45f);
            CreateBox("Frame",      bed.transform, new Vector3(0f, 0.28f, 0f),     new Vector3(1.92f, 0.44f, 2.62f), matWoodDark, false);
            CreateBox("Headboard",  bed.transform, new Vector3(0f, 0.86f, 1.24f),  new Vector3(1.96f, 1.08f, 0.16f), matWoodDark, false);
            CreateBox("Footboard",  bed.transform, new Vector3(0f, 0.54f,-1.24f),  new Vector3(1.96f, 0.58f, 0.14f), matWoodDark, false);
            for (int px = -1; px <= 1; px += 2)
                for (int pz = -1; pz <= 1; pz += 2)
                    CreateBox($"Post_{px}_{pz}", bed.transform, new Vector3(px * 0.92f, 0.72f, pz * 1.24f), new Vector3(0.14f, 1.44f, 0.14f), matWoodDark, false);
            CreateBox("Mattress",   bed.transform, new Vector3(0f, 0.54f, -0.02f), new Vector3(1.78f, 0.18f, 2.38f), matPillow, false);
            CreateBox("Blanket",    bed.transform, new Vector3(0f, 0.63f, -0.26f), new Vector3(1.82f, 0.15f, 1.78f), matBedCoral, false);
            CreateBox("QuiltStripe",bed.transform, new Vector3(0f, 0.65f, -0.52f), new Vector3(1.83f, 0.15f, 0.32f), matNoteGlow, false);
            CreateBox("SheetFold",  bed.transform, new Vector3(0f, 0.66f,  0.48f), new Vector3(1.83f, 0.16f, 0.30f), matPillow, false);
            CreateBox("Pillow_L",   bed.transform, new Vector3(-0.42f, 0.72f, 0.88f), new Vector3(0.74f, 0.18f, 0.48f), matPillow, false);
            CreateBox("Pillow_R",   bed.transform, new Vector3( 0.42f, 0.72f, 0.88f), new Vector3(0.74f, 0.18f, 0.48f), matPillow, false);
            CreateCylinder("BedsideMat", bed.transform, new Vector3(1.28f, 0.018f, -0.10f), new Vector3(0.85f, 0.016f, 1.65f), matNoteGlow, false);
            BoxCollider bedCol = bed.AddComponent<BoxCollider>();
            bedCol.center = new Vector3(0f, 0.60f, 0f); bedCol.size = new Vector3(2.00f, 1.20f, 2.68f);

            GameObject nightStand = new GameObject("Prop_Nightstand");
            nightStand.transform.SetParent(worldRoot.transform, false);
            nightStand.transform.localPosition = new Vector3(-1.82f, 0f, 3.38f);
            CreateBox("Cabinet",  nightStand.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.78f, 0.76f, 0.68f), matWoodDark, true);
            CreateBox("Drawer",   nightStand.transform, new Vector3(0f, 0.48f,-0.33f), new Vector3(0.62f, 0.24f, 0.05f), matWoodHoney, false);
            CreateCylinder("LampStem",  nightStand.transform, new Vector3(-0.14f, 0.90f, 0f), new Vector3(0.10f, 0.18f, 0.10f), matBrass, false);
            CreateCylinder("LampShade", nightStand.transform, new Vector3(-0.14f, 1.14f, 0f), new Vector3(0.42f, 0.20f, 0.42f), matLantern, false);
            CreateCylinder("Clock",     nightStand.transform, new Vector3( 0.20f, 0.86f, -0.08f), new Vector3(0.20f, 0.08f, 0.20f), matRugTeal, false, Quaternion.Euler(90f, 0f, 0f));

            // 2) Cozy Stone Fireplace & Chimney on Left Wall with Glowing Embers & Mantelpiece!
            GameObject fire = new GameObject("Prop_StoneFireplace");
            fire.transform.SetParent(worldRoot.transform, false);
            fire.transform.localPosition = new Vector3(-4.25f, 0f, -0.35f);
            CreateBox("HearthSlab", fire.transform, new Vector3(0.32f, 0.06f, 0f), new Vector3(1.18f, 0.12f, 1.95f), matStoneMid, false);
            CreateBox("Pillar_N",   fire.transform, new Vector3(0.12f, 0.72f,  0.68f), new Vector3(0.68f, 1.32f, 0.46f), matStoneLight, false);
            CreateBox("Pillar_S",   fire.transform, new Vector3(0.12f, 0.72f, -0.68f), new Vector3(0.68f, 1.32f, 0.46f), matStoneLight, false);
            CreateBox("FireBack",   fire.transform, new Vector3(-0.14f,0.68f,  0f),    new Vector3(0.22f, 1.24f, 1.05f), matStoneDark, false);
            CreateBox("MantelBeam", fire.transform, new Vector3(0.18f, 1.44f,  0f),    new Vector3(0.84f, 0.18f, 2.05f), matWoodDark, false);
            CreateBox("Chimney",    fire.transform, new Vector3(0.04f, 2.22f,  0f),    new Vector3(0.54f, 1.42f, 1.18f), matStoneMid, false);
            // Firewood & glowing hearth embers
            CreateCylinder("Log_1", fire.transform, new Vector3(0.14f, 0.20f, -0.16f), new Vector3(0.16f, 0.36f, 0.16f), matWoodDark, false, Quaternion.Euler(78f, 15f, 0f));
            CreateCylinder("Log_2", fire.transform, new Vector3(0.18f, 0.22f,  0.14f), new Vector3(0.16f, 0.36f, 0.16f), matWoodDark, false, Quaternion.Euler(-72f,-12f, 0f));
            CreateCustomMesh("EmberCore", fire.transform, icoMesh, new Vector3(0.16f, 0.32f, 0f), new Vector3(0.36f, 0.28f, 0.44f), matAtomRed);
            CreateCustomMesh("FlameTip",  fire.transform, icoMesh, new Vector3(0.18f, 0.50f, 0.02f), new Vector3(0.22f, 0.34f, 0.24f), matLantern);
            // Mantelpiece decor
            CreateBox("PhotoFrame", fire.transform, new Vector3(0.22f, 1.68f, -0.45f), new Vector3(0.08f, 0.32f, 0.26f), matBrass, false, Quaternion.Euler(0f, 12f, 0f));
            CreateCylinder("Vase",  fire.transform, new Vector3(0.22f, 1.68f,  0.52f), new Vector3(0.20f, 0.16f, 0.20f), matRugTeal, false);
            BoxCollider fCol = fire.AddComponent<BoxCollider>();
            fCol.center = new Vector3(0.22f, 0.95f, 0f); fCol.size = new Vector3(1.05f, 1.90f, 1.95f);

            // 3) Tall Bookshelf with 15 Books, Trailing Ivy & Mini Armillary (back-center)
            GameObject shelf = new GameObject("Prop_Bookshelf");
            shelf.transform.SetParent(worldRoot.transform, false);
            shelf.transform.localPosition = new Vector3(-0.35f, 0f, 3.58f);
            CreateBox("ShelfFrame", shelf.transform, new Vector3(0f, 1.15f, 0f), new Vector3(1.75f, 2.30f, 0.54f), matWoodDark, true);
            CreateBox("ShelfBack",  shelf.transform, new Vector3(0f, 1.15f, 0.22f), new Vector3(1.62f, 2.18f, 0.08f), matWoodHoney, false);
            Material[] bookMats = { matAtomRed, matRugTeal, matGrassTop, matPurple, matBrass, matBedCoral };
            for (int r = 0; r < 3; r++)
            {
                float sy = 0.52f + r * 0.64f;
                CreateBox($"Plank_{r}", shelf.transform, new Vector3(0f, sy, 0f), new Vector3(1.62f, 0.07f, 0.50f), matWoodOak, false);
                for (int b = 0; b < 5; b++)
                {
                    float tilt = b == 4 ? -14f : 0f;
                    CreateBox($"Book_{r}_{b}", shelf.transform,
                        new Vector3(-0.56f + b * 0.26f, sy + 0.20f, -0.02f),
                        new Vector3(0.15f, 0.34f + (b % 2) * 0.06f, 0.32f),
                        bookMats[(r * 2 + b) % bookMats.Length], false, Quaternion.Euler(0f, 0f, tilt));
                }
            }
            CreateCustomMesh("MiniArmillary", shelf.transform, torusMesh, new Vector3(0.38f, 2.48f, 0f), Vector3.one * 0.25f, matBrass);
            CreateCustomMesh("ShelfIvy_1",    shelf.transform, icoMesh,   new Vector3(-0.58f, 2.36f, -0.18f), new Vector3(0.34f, 0.24f, 0.32f), matBushMid);
            CreateCustomMesh("ShelfIvy_2",    shelf.transform, icoMesh,   new Vector3(-0.70f, 2.12f, -0.26f), new Vector3(0.22f, 0.30f, 0.20f), matBushMid);

            // 4) Mito's Tinkerer Workbench, Pegboard Tool Wall, Chair, Holo-Monitors & Field Notebook (top-right)
            GameObject desk = new GameObject("Interact_MitoDesk");
            desk.transform.SetParent(worldRoot.transform, false);
            desk.transform.localPosition = new Vector3(2.65f, 0f, 2.65f);
            CreateBox("DeskTop",   desk.transform, new Vector3(0f, 0.84f, 0f), new Vector3(2.35f, 0.12f, 1.15f), matWoodDark, false);
            CreateBox("DrawerL",   desk.transform, new Vector3(-0.82f, 0.42f, 0f), new Vector3(0.60f, 0.80f, 0.98f), matWoodHoney, false);
            CreateBox("DrawerPull1",desk.transform,new Vector3(-0.82f, 0.62f,-0.50f), new Vector3(0.22f, 0.05f, 0.04f), matBrass, false);
            CreateBox("DrawerPull2",desk.transform,new Vector3(-0.82f, 0.34f,-0.50f), new Vector3(0.22f, 0.05f, 0.04f), matBrass, false);
            CreateBox("LegR",      desk.transform, new Vector3( 0.98f, 0.42f, 0f), new Vector3(0.16f, 0.80f, 0.98f), matWoodDark, false);
            CreateBox("MonitorMain",desk.transform,new Vector3(-0.58f, 1.28f, 0.24f), new Vector3(0.92f, 0.58f, 0.06f), matHoloBlue, false, Quaternion.Euler(-10f, 12f, 0f));
            CreateBox("MonitorAux", desk.transform,new Vector3( 0.28f, 1.22f, 0.34f), new Vector3(0.56f, 0.42f, 0.05f), matPortal,   false, Quaternion.Euler(-8f, -16f, 0f));
            CreateBox("MonStand",  desk.transform, new Vector3(-0.58f, 0.96f, 0.28f), new Vector3(0.20f, 0.18f, 0.20f), matDarkMetal, false);
            CreateBox("Journal",   desk.transform, new Vector3( 0.28f, 0.93f,-0.12f), new Vector3(0.64f, 0.08f, 0.48f), matNoteGlow, false, Quaternion.Euler(0f, -12f, 0f));
            CreateCylinder("DeskLamp", desk.transform, new Vector3(0.92f, 1.18f, 0.26f), new Vector3(0.30f, 0.18f, 0.30f), matLantern, false);
            // Pegboard tool rack mounted on back wall above desk
            CreateBox("Pegboard",  desk.transform, new Vector3(0f, 1.85f, 1.22f), new Vector3(2.05f, 0.86f, 0.06f), matWoodHoney, false);
            CreateBox("Tool_Wrench",desk.transform,new Vector3(-0.62f, 1.88f, 1.18f), new Vector3(0.10f, 0.46f, 0.05f), matDarkMetal, false, Quaternion.Euler(0f, 0f, 15f));
            CreateBox("Tool_Rule", desk.transform, new Vector3(-0.24f, 1.85f, 1.18f), new Vector3(0.42f, 0.10f, 0.05f), matBrass, false);
            CreateBox("PosterMap", desk.transform, new Vector3( 0.52f, 1.86f, 1.18f), new Vector3(0.76f, 0.56f, 0.05f), matRugTeal, false);
            // Cushioned Desk Chair
            CreateBox("ChairSeat", desk.transform, new Vector3(0.22f, 0.48f, -0.84f), new Vector3(0.64f, 0.10f, 0.60f), matWoodOak, false);
            CreateBox("ChairPad",  desk.transform, new Vector3(0.22f, 0.55f, -0.84f), new Vector3(0.56f, 0.06f, 0.52f), matRugTeal, false);
            CreateBox("ChairBack", desk.transform, new Vector3(0.22f, 0.86f, -1.10f), new Vector3(0.64f, 0.68f, 0.10f), matWoodDark, false);
            BoxCollider dCol = desk.AddComponent<BoxCollider>();
            dCol.center = new Vector3(0f, 0.65f, -0.15f); dCol.size = new Vector3(2.40f, 1.30f, 1.48f);
            desk.AddComponent<DialogueInteractable>().Configure(
                "ESCRITORIO DE MITO",
                "[A] Leer Cuaderno de Campo",
                new[]
                {
                    "Apuntes de Mito: 'La Red Raíz conectaba todas las islas hasta la Tormenta de Ruido.'",
                    "'Aprender significa observar datos reales, verificar evidencia y corregir nuestras hipótesis.' (+1 Cuaderno de Campo)"
                },
                "casa_mito_read_journal",
                "casa_mito_read_journal",
                new[]
                {
                    "Tu cuaderno de campo ya está guardado en tu mochila ([Y] para revisarlo o guardar partida)."
                },
                2.75f, 2.30f, "notas_mito", 1);

            // 5) Kitchenette Counter & Cozy Breakfast Table Nook (mid-right / lower-right)
            GameObject kitchen = new GameObject("Prop_KitchenetteNook");
            kitchen.transform.SetParent(worldRoot.transform, false);
            kitchen.transform.localPosition = new Vector3(3.55f, 0f, -0.55f);
            CreateBox("Counter",   kitchen.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.92f, 0.92f, 2.25f), matWoodHoney, true);
            CreateBox("CounterTop",kitchen.transform, new Vector3(0f, 0.94f, 0f), new Vector3(0.98f, 0.07f, 2.32f), matStoneLight, false);
            CreateBox("SinkBasin", kitchen.transform, new Vector3(0f, 0.96f, 0.55f), new Vector3(0.58f, 0.05f, 0.68f), matDarkMetal, false);
            CreateCylinder("Burner",kitchen.transform,new Vector3(0f, 0.98f,-0.52f), new Vector3(0.46f, 0.02f, 0.46f), matDarkMetal, false);
            CreateCylinder("Kettle",kitchen.transform,new Vector3(0f, 1.12f,-0.52f), new Vector3(0.32f, 0.14f, 0.32f), matBrass, false);

            GameObject dTable = new GameObject("Prop_BreakfastTable");
            dTable.transform.SetParent(worldRoot.transform, false);
            dTable.transform.localPosition = new Vector3(1.95f, 0f, -1.55f);
            CreateCylinder("TableTop", dTable.transform, new Vector3(0f, 0.72f, 0f), new Vector3(1.25f, 0.05f, 1.25f), matWoodOak, false);
            CreateCylinder("TableStem",dTable.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.22f, 0.36f, 0.22f), matWoodDark, true);
            CreateCylinder("Mug_1",    dTable.transform, new Vector3(-0.26f, 0.82f, 0.12f), new Vector3(0.14f, 0.08f, 0.14f), matBedCoral, false);
            CreateCylinder("Bowl",     dTable.transform, new Vector3( 0.18f, 0.81f,-0.10f), new Vector3(0.28f, 0.06f, 0.28f), matPillow, false);
            CreateCylinder("Stool_1",  dTable.transform, new Vector3(-0.78f, 0.24f, 0f), new Vector3(0.42f, 0.24f, 0.42f), matWoodDark, false);

            // 6) Miniature Floating Island Maquette + Storage Chest & Potted Ferns!
            GameObject maquette = new GameObject("Prop_IslandMaquette");
            maquette.transform.SetParent(worldRoot.transform, false);
            maquette.transform.localPosition = new Vector3(3.45f, 0f, 1.15f);
            CreateCylinder("Pedestal", maquette.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.68f, 0.45f, 0.68f), matWoodDark, true);
            GameObject miniFloating = new GameObject("MiniIsland");
            miniFloating.transform.SetParent(maquette.transform, false);
            miniFloating.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            miniFloating.AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 28f, 0f));
            CreateCustomMesh("MiniCliff", miniFloating.transform, icoMesh, Vector3.zero, new Vector3(0.52f, 0.38f, 0.52f), matWoodDark);
            CreateCylinder("MiniGrass", miniFloating.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.56f, 0.06f, 0.56f), matGrassTop, false);

            GameObject chest = new GameObject("Prop_StorageChest");
            chest.transform.SetParent(worldRoot.transform, false);
            chest.transform.localPosition = new Vector3(-3.55f, 0f, -2.05f);
            CreateBox("ChestBody", chest.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.95f, 0.68f, 1.35f), matWoodDark, true);
            CreateBox("ChestLid",  chest.transform, new Vector3(0f, 0.70f, 0f), new Vector3(0.98f, 0.10f, 1.38f), matWoodHoney, false);
            CreateBox("ChestTrim", chest.transform, new Vector3(0.48f, 0.42f, 0f), new Vector3(0.08f, 0.18f, 0.26f), matBrass, false);

            BuildIndoorPottedPlant(worldRoot.transform, new Vector3(-3.65f, 0f, -3.15f), icoMesh, matBedCoral, matBushMid);
            BuildIndoorPottedPlant(worldRoot.transform, new Vector3( 3.65f, 0f, -2.85f), icoMesh, matBedCoral, matBushMid);

            // Exit Door back to Aldea Brisa
            BuildInteriorExitDoor(worldRoot.transform, new Vector3(0f, 0f, -3.65f), matWoodDark, matPortal,
                "[A] Salir a Aldea Brisa", "AldeaBrisa", AldeaScenePath, "from_casa_mito");

            Vector2[] roomPoly =
            {
                new Vector2(-4.05f, -3.35f),
                new Vector2( 4.05f, -3.35f),
                new Vector2( 4.05f,  3.35f),
                new Vector2(-4.05f,  3.35f)
            };
            SetupIslandSystems("CASA DE MITO", roomPoly, worldRoot.transform, new Vector3(0f, 0f, -2.35f), 0f,
                new Vector3(0f, 0.48f, 0f), 39f, 10.2f, mitoPrefab, nimboPrefab, solidBg: true, minZoom: 5.5f, maxZoom: 17.5f);

            EditorSceneManager.SaveScene(scene, InteriorCasaMitoPath);
            Debug.Log("[Perceptron] Interior_CasaMito.unity built.");
        }

        private static void BuildInteriorLabLumaScene(GameObject mitoPrefab, GameObject nimboPrefab, ChallengeDefinitionSO nimboChallenge)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(null);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();
            Material matTileLight  = GetMat("LabTileLight","#D6DDD6", 0.12f);
            Material matTileMid    = GetMat("LabTileMid",  "#BCC7BE", 0.12f);
            Material matStoneDark  = GetMat("StoneDark",   "#6F727A", 0.08f);
            Material matDarkMetal  = GetMat("DarkMetal",   "#4A545E", 0.25f, 0.25f);
            Material matSilver     = GetMat("SilverMetal", "#B4BFC8", 0.35f, 0.35f);
            Material matLabWall    = GetMat("LabWall",     "#DCE2D4", 0.06f);
            Material matLabGreen   = GetMat("LabGreen",    "#6AA154", 0.09f);
            Material matLumaTeal   = GetMat("LumaTeal",    "#2A92A8", 0.10f);
            Material matHoloBlue   = GetTransparentMat("HoloScreen", new Color(0.36f, 0.88f, 1.00f, 0.62f), "#28B8E8");
            Material matOrangeGem  = GetMat("Nimbo_Orange","#F28430", 0.14f, 0f, "#4D1F05");
            Material matVioletGem  = GetMat("RoofPurple",  "#B85AB6", 0.14f);
            Material matBlueGem    = GetMat("WindowBlue",  "#3B82F6", 0.20f);
            Material matPotionPink = GetMat("PotionPink",  "#E356CC", 0.20f, 0f, "#A62890");
            Material matPotionGrn  = GetMat("PotionGreen", "#5BE64C", 0.20f, 0f, "#2EA825");
            Material matPortal     = GetMat("PortalGlow",  "#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matWoodDark   = GetMat("WoodDark",    "#8B5634", 0.08f);
            Material matBushMid    = GetMat("BushMid",     "#67A330", 0.08f);

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            BuildDetailedRoomShell(worldRoot.transform, 9.8f, 8.2f, matTileLight, matTileMid, matStoneDark, matLabWall, matPortal, checkeredTiles: true);

            // Central diagnostic floor emblem
            CreateCylinder("Lab_FloorRingOuter", worldRoot.transform, new Vector3(0f, 0.020f, 0.1f), new Vector3(3.60f, 0.018f, 3.60f), matLumaTeal, false);
            CreateCylinder("Lab_FloorRingInner", worldRoot.transform, new Vector3(0f, 0.026f, 0.1f), new Vector3(3.05f, 0.018f, 3.05f), matTileLight, false);

            // Root-Network Server / Telemetry Racks (back-left corner)
            for (int r = 0; r < 2; r++)
            {
                GameObject rack = new GameObject($"Prop_TelemetryRack_{r + 1}");
                rack.transform.SetParent(worldRoot.transform, false);
                rack.transform.localPosition = new Vector3(-4.15f, 0f, 2.65f - r * 1.45f);
                CreateBox("Cabinet", rack.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.86f, 2.30f, 1.18f), matDarkMetal, true);
                for (int led = 0; led < 4; led++)
                {
                    Material ledMat = (led + r) % 2 == 0 ? matPortal : matPotionGrn;
                    CreateBox($"LED_{led}", rack.transform, new Vector3(0.44f, 0.65f + led * 0.42f, 0f), new Vector3(0.04f, 0.12f, 0.82f), ledMat, false);
                }
            }

            // Specimen & Crystal Calibration Bench with Microscope & Glowing Flasks (back-center-left)
            GameObject bench = new GameObject("Interact_CalibrationBench");
            bench.transform.SetParent(worldRoot.transform, false);
            bench.transform.localPosition = new Vector3(-1.35f, 0f, 2.35f);
            CreateBox("Table", bench.transform, new Vector3(0f, 0.48f, 0f), new Vector3(2.65f, 0.92f, 1.15f), matStoneDark, false);
            CreateBox("Mat",   bench.transform, new Vector3(0f, 0.96f, 0f), new Vector3(2.45f, 0.05f, 0.95f), matLabGreen, false);
            CreateCustomMesh("Gem_O1", bench.transform, icoMesh, new Vector3(-0.75f, 1.18f, -0.05f), Vector3.one * 0.26f, matOrangeGem);
            CreateCustomMesh("Gem_B1", bench.transform, icoMesh, new Vector3(-0.25f, 1.18f,  0.12f), Vector3.one * 0.24f, matBlueGem);
            CreateCustomMesh("Gem_V1", bench.transform, icoMesh, new Vector3( 0.22f, 1.18f, -0.05f), Vector3.one * 0.24f, matVioletGem);
            // Microscope & reagent flasks
            CreateCylinder("ScopeBase", bench.transform, new Vector3(0.82f, 1.04f, 0.10f), new Vector3(0.32f, 0.06f, 0.32f), matSilver, false);
            CreateCylinder("ScopeTube", bench.transform, new Vector3(0.82f, 1.28f, 0.06f), new Vector3(0.10f, 0.24f, 0.10f), matDarkMetal, false, Quaternion.Euler(22f, 0f, 0f));
            CreateCylinder("VialPink",  bench.transform, new Vector3(-1.05f, 1.12f, 0.24f), new Vector3(0.16f, 0.16f, 0.16f), matPotionPink, false);
            CreateCylinder("VialGreen", bench.transform, new Vector3(-0.82f, 1.14f, 0.28f), new Vector3(0.16f, 0.18f, 0.16f), matPotionGrn, false);
            BoxCollider bCol = bench.AddComponent<BoxCollider>();
            bCol.center = new Vector3(0f, 0.62f, 0f); bCol.size = new Vector3(2.70f, 1.25f, 1.25f);
            bench.AddComponent<DialogueInteractable>().Configure(
                "MESA DE CALIBRACIÓN DE LUMA",
                "[A] Examinar Muestras de Datos",
                new[]
                {
                    "Notas de Dra. Luma: 'NEXO falló porque solo utilizó registros de las islas más conectadas sin limpiar ruido.'",
                    "'Un conjunto limpio separa las muestras naranjas válidas de las muestras azules y violetas fuera de criterio.' (+1 Registro de Calibración)"
                },
                "lab_luma_read_samples",
                "lab_luma_read_samples",
                new[]
                {
                    "Muestras de referencia: los cristales naranjas representan lecturas limpias de Aldea Brisa; los azules y violetas son ruido de tormenta."
                },
                2.75f, 2.25f, "muestra_luma", 1);

            // Back-Wall Data Scatter-Plot Whiteboard (Clean Orange Cluster vs Blue/Violet Noise)
            GameObject board = new GameObject("Prop_DataScatterBoard");
            board.transform.SetParent(worldRoot.transform, false);
            board.transform.localPosition = new Vector3(0.25f, 1.95f, 3.92f);
            CreateBox("Frame",  board.transform, Vector3.zero, new Vector3(2.45f, 1.25f, 0.08f), matDarkMetal, false);
            CreateBox("Canvas", board.transform, new Vector3(0f, 0f, -0.03f), new Vector3(2.28f, 1.08f, 0.05f), matTileLight, false);
            CreateBox("Divider",board.transform, new Vector3(0.05f, 0f, -0.06f), new Vector3(0.05f, 0.96f, 0.04f), matLumaTeal, false, Quaternion.Euler(0f, 0f, 18f));
            CreateSphere("Pt_O1", board.transform, new Vector3(-0.65f,  0.22f, -0.07f), Vector3.one * 0.14f, matOrangeGem);
            CreateSphere("Pt_O2", board.transform, new Vector3(-0.42f, -0.12f, -0.07f), Vector3.one * 0.14f, matOrangeGem);
            CreateSphere("Pt_O3", board.transform, new Vector3(-0.78f, -0.20f, -0.07f), Vector3.one * 0.14f, matOrangeGem);
            CreateSphere("Pt_B1", board.transform, new Vector3( 0.58f,  0.25f, -0.07f), Vector3.one * 0.14f, matBlueGem);
            CreateSphere("Pt_V1", board.transform, new Vector3( 0.78f, -0.18f, -0.07f), Vector3.one * 0.14f, matVioletGem);

            // Practice Dual-Screen STEAM Simulator Console (top-right)
            GameObject sim = new GameObject("Terminal_LabSimulator");
            sim.transform.SetParent(worldRoot.transform, false);
            sim.transform.localPosition = new Vector3(2.55f, 0f, 2.35f);
            CreateBox("Sim_Base",   sim.transform, new Vector3(0f, 0.54f, 0f), new Vector3(1.45f, 1.02f, 0.92f), matStoneDark, false);
            CreateBox("Sim_Keys",   sim.transform, new Vector3(0f, 1.06f, 0.28f), new Vector3(1.18f, 0.08f, 0.36f), matPortal, false, Quaternion.Euler(16f, 0f, 0f));
            GameObject simScreen = CreateBox("Sim_Screen", sim.transform, new Vector3(0f, 1.48f, -0.06f), new Vector3(1.52f, 0.88f, 0.14f), matHoloBlue, false, Quaternion.Euler(-8f, 0f, 0f));
            CreateCylinder("StoolSeat", sim.transform, new Vector3(0f, 0.52f, -0.92f), new Vector3(0.56f, 0.08f, 0.56f), matLumaTeal, false);
            CreateCylinder("StoolStem", sim.transform, new Vector3(0f, 0.26f, -0.92f), new Vector3(0.12f, 0.26f, 0.12f), matSilver, false);
            BoxCollider sCol = sim.AddComponent<BoxCollider>();
            sCol.center = new Vector3(0f, 0.85f, -0.15f); sCol.size = new Vector3(1.55f, 1.70f, 1.35f);
            sim.AddComponent<SteamTerminalInteractable>().Configure(
                nimboChallenge, simScreen.GetComponent<Renderer>(), matHoloBlue, matHoloBlue, practiceMode: true, radius: 2.75f, promptHeight: 2.35f);

            // Side Bio-Specimens & Counter
            BuildIndoorPottedPlant(worldRoot.transform, new Vector3(-3.95f, 0f, -2.55f), icoMesh, matLabGreen, matBushMid);
            BuildIndoorPottedPlant(worldRoot.transform, new Vector3( 3.95f, 0f, -2.55f), icoMesh, matLabGreen, matBushMid);

            // Exit Door back to Aldea Brisa
            BuildInteriorExitDoor(worldRoot.transform, new Vector3(0f, 0f, -3.65f), matWoodDark, matPortal,
                "[A] Salir a Aldea Brisa", "AldeaBrisa", AldeaScenePath, "from_lab_luma");

            Vector2[] roomPoly =
            {
                new Vector2(-4.15f, -3.35f),
                new Vector2( 4.15f, -3.35f),
                new Vector2( 4.15f,  3.35f),
                new Vector2(-4.15f,  3.35f)
            };
            SetupIslandSystems("LABORATORIO DE DRA. LUMA", roomPoly, worldRoot.transform, new Vector3(0f, 0f, -2.25f), 0f,
                new Vector3(0f, 0.45f, 0f), 39f, 10.8f, mitoPrefab, nimboPrefab, solidBg: true, minZoom: 5.5f, maxZoom: 18.0f);

            EditorSceneManager.SaveScene(scene, InteriorLabLumaPath);
            Debug.Log("[Perceptron] Interior_LabLuma.unity built.");
        }

        private static void BuildInteriorObservatorioScene(GameObject mitoPrefab, GameObject nimboPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(null);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();
            Mesh torusMesh = GetOrCreateFlatTorusMesh("Mesh_FlatTorus_Orbit", 1.0f, 0.065f, 20, 6);

            Material matMarbleLight= GetMat("ObsMarbleL",  "#EAE4D7", 0.14f);
            Material matMarbleTeal = GetMat("ObsMarbleT",  "#2A5D72", 0.16f);
            Material matWoodDark   = GetMat("WoodDark",    "#8B5634", 0.08f);
            Material matWoodOak    = GetMat("WallWood",    "#C99B68", 0.08f);
            Material matWallCream  = GetMat("WallCream",   "#F0D6A8", 0.06f);
            Material matRoofCoral  = GetMat("RoofCoral",   "#E87643", 0.10f);
            Material matBrass      = GetMat("BrassGold",   "#D9A648", 0.32f, 0.28f);
            Material matSilver     = GetMat("SilverMetal", "#B4BFC8", 0.36f, 0.35f);
            Material matDarkMetal  = GetMat("DarkMetal",   "#4A545E", 0.26f, 0.26f);
            Material matPortal     = GetMat("PortalGlow",  "#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matLantern    = GetMat("LanternGlow", "#FFBE48", 0.20f, 0f, "#E08A1E");
            Material matOrange     = GetMat("Nimbo_Orange","#F28430", 0.14f, 0f, "#4D1F05");
            Material matHoloBlue   = GetTransparentMat("HoloScreen", new Color(0.36f, 0.88f, 1.00f, 0.62f), "#28B8E8");

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            BuildDetailedRoomShell(worldRoot.transform, 10.2f, 8.6f, matMarbleLight, matMarbleTeal, matWoodDark, matWallCream, matPortal, checkeredTiles: true, curtainMat: matRoofCoral);

            // Celestial Brass Astrolabe Floor Medallion
            CreateCylinder("Astrolabe_Outer", worldRoot.transform, new Vector3(0f, 0.018f, 0.35f), new Vector3(4.60f, 0.016f, 4.60f), matBrass, false);
            CreateCylinder("Astrolabe_Mid",   worldRoot.transform, new Vector3(0f, 0.024f, 0.35f), new Vector3(4.15f, 0.016f, 4.15f), matMarbleTeal, false);
            CreateCylinder("Astrolabe_Inner", worldRoot.transform, new Vector3(0f, 0.030f, 0.35f), new Vector3(2.65f, 0.016f, 2.65f), matBrass, false);

            // 1) Monumental Great Refracting Telescope on Stepped Rotunda Pier (back-left / center-north)
            GameObject greatScope = new GameObject("Landmark_GreatTelescope");
            greatScope.transform.SetParent(worldRoot.transform, false);
            greatScope.transform.localPosition = new Vector3(-1.85f, 0f, 1.95f);
            CreateCylinder("Pier_Step1", greatScope.transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.25f, 0.12f, 2.25f), matDarkMetal, false);
            CreateCylinder("Pier_Step2", greatScope.transform, new Vector3(0f, 0.32f, 0f), new Vector3(1.65f, 0.14f, 1.65f), matBrass, false);
            CreateCylinder("MountPillar",greatScope.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.58f, 0.78f, 0.58f), matDarkMetal, false);
            CreateCustomMesh("DeclinationRing", greatScope.transform, torusMesh, new Vector3(0f, 1.95f, 0f), Vector3.one * 0.62f, matBrass);

            GameObject barrel = new GameObject("Telescope_Barrel");
            barrel.transform.SetParent(greatScope.transform, false);
            barrel.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            barrel.transform.localRotation = Quaternion.Euler(-34f, 28f, 0f);
            CreateCylinder("MainTube",   barrel.transform, new Vector3(0f, 0f, 0.45f), new Vector3(0.46f, 1.35f, 0.46f), matSilver, false, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("BrassCollar1",barrel.transform,new Vector3(0f, 0f,-0.55f), new Vector3(0.52f, 0.10f, 0.52f), matBrass,  false, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("BrassCollar2",barrel.transform,new Vector3(0f, 0f, 1.55f), new Vector3(0.56f, 0.14f, 0.56f), matBrass,  false, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("LensGlow",   barrel.transform, new Vector3(0f, 0f, 1.72f), new Vector3(0.44f, 0.03f, 0.44f), matPortal, false, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("FinderScope",barrel.transform, new Vector3(0.28f, 0.24f, 0.20f), new Vector3(0.12f, 0.55f, 0.12f), matBrass, false, Quaternion.Euler(90f, 0f, 0f));
            BoxCollider gsCol = greatScope.AddComponent<BoxCollider>();
            gsCol.center = new Vector3(0f, 1.1f, 0f); gsCol.size = new Vector3(2.25f, 2.2f, 2.25f);

            // 2) Interactive 3D Holographic Archipelago Orrery (Act I First Signal Climax!)
            GameObject orrery = new GameObject("Interact_HoloArchipelagoOrrery");
            orrery.transform.SetParent(worldRoot.transform, false);
            orrery.transform.localPosition = new Vector3(2.05f, 0f, 1.65f);
            CreateCylinder("ConsoleBase", orrery.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.85f, 0.45f, 1.85f), matDarkMetal, false);
            CreateCylinder("ConsoleRim",  orrery.transform, new Vector3(0f, 0.92f, 0f), new Vector3(2.05f, 0.06f, 2.05f), matBrass, false);
            CreateCylinder("HoloField",   orrery.transform, new Vector3(0f, 0.98f, 0f), new Vector3(1.78f, 0.03f, 1.78f), matHoloBlue, false);

            GameObject orbitSys = new GameObject("Orbiting_8_Islands");
            orbitSys.transform.SetParent(orrery.transform, false);
            orbitSys.transform.localPosition = new Vector3(0f, 1.52f, 0f);
            orbitSys.AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 18f, 0f));
            CreateSphere("Nexo_Core", orbitSys.transform, Vector3.zero, Vector3.one * 0.34f, matPortal);
            CreateCustomMesh("OrbitTrack", orbitSys.transform, torusMesh, Vector3.zero, Vector3.one * 0.92f, matBrass).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int k = 0; k < 8; k++)
            {
                float ka = (k / 8f) * Mathf.PI * 2f;
                Vector3 ip = new Vector3(Mathf.Cos(ka) * 0.92f, Mathf.Sin(k * 1.7f) * 0.10f, Mathf.Sin(ka) * 0.92f);
                CreateCustomMesh($"MiniNode_{k}", orbitSys.transform, icoMesh, ip, new Vector3(0.20f, 0.15f, 0.20f), k < 2 ? matPortal : matOrange);
            }
            CapsuleCollider oCol = orrery.AddComponent<CapsuleCollider>();
            oCol.center = new Vector3(0f, 0.95f, 0f); oCol.radius = 1.08f; oCol.height = 1.9f;
            orrery.AddComponent<ActOneNpcDialogueInteractable>().Configure(
                ActOneSpeakerRole.PlazaObservatory, "[A] Sincronizar Mapa del Archipiélago", 2.85f, 2.45f);

            // 3) Star-Chart Desk & Collectible Celestial Map (left side) + Archive Bookcases
            GameObject chartDesk = new GameObject("Interact_StarChartDesk");
            chartDesk.transform.SetParent(worldRoot.transform, false);
            chartDesk.transform.localPosition = new Vector3(-3.35f, 0f, -1.15f);
            CreateBox("Desk",  chartDesk.transform, new Vector3(0f, 0.46f, 0f), new Vector3(1.25f, 0.88f, 1.85f), matWoodDark, true);
            CreateBox("Chart", chartDesk.transform, new Vector3(0.08f, 0.93f, 0f), new Vector3(0.85f, 0.04f, 1.35f), matWallCream, false);
            CreateCustomMesh("MiniGlobe", chartDesk.transform, torusMesh, new Vector3(-0.22f, 1.18f, 0.55f), Vector3.one * 0.24f, matBrass);
            chartDesk.AddComponent<DialogueInteractable>().Configure(
                "ARCHIVO DE CARTAS CELESTES",
                "[A] Examinar Carta Estelar",
                new[]
                {
                    "Registro del Observatorio: 'Las corrientes de nubes conectan 8 regiones desde Aldea Brisa hasta la Zona de Ruido.'",
                    "Has guardado una copia de la Carta de Rutas en tu cuaderno ([Y]). (+1 Carta Estelar)"
                },
                "obs_read_starchart", "obs_read_starchart",
                new[] { "Las coordenadas de las 8 regiones ya están registradas en tu cuaderno de campo." },
                2.55f, 2.05f, "mapa_estelar", 1);

            // Back-wall Star Map Tapestry & Bookcase
            CreateBox("BackShelf", worldRoot.transform, new Vector3(0.85f, 1.15f, 3.88f), new Vector3(2.25f, 2.25f, 0.48f), matWoodDark, true);
            for (int r = 0; r < 3; r++)
                CreateBox($"ObsShelfRow_{r}", worldRoot.transform, new Vector3(0.85f, 0.55f + r * 0.65f, 3.85f), new Vector3(2.05f, 0.28f, 0.36f), r % 2 == 0 ? matRoofCoral : matBrass, false);

            BuildLanternPost(worldRoot.transform, new Vector3(-3.95f, 0f, -2.95f), 45f, matWoodDark, matDarkMetal, matLantern);
            BuildLanternPost(worldRoot.transform, new Vector3( 3.95f, 0f, -2.95f),-45f, matWoodDark, matDarkMetal, matLantern);

            BuildInteriorExitDoor(worldRoot.transform, new Vector3(0f, 0f, -3.85f), matWoodDark, matPortal,
                "[A] Salir a Plaza de la Ciencia", "PlazaDeLaCiencia", PlazaScenePath, "from_observatorio");

            Vector2[] roomPoly =
            {
                new Vector2(-4.35f, -3.55f),
                new Vector2( 4.35f, -3.55f),
                new Vector2( 4.35f,  3.55f),
                new Vector2(-4.35f,  3.55f)
            };
            SetupIslandSystems("OBSERVATORIO DE DATOS", roomPoly, worldRoot.transform, new Vector3(0f, 0f, -2.45f), 0f,
                new Vector3(0f, 0.50f, 0f), 39f, 11.2f, mitoPrefab, nimboPrefab, solidBg: true, minZoom: 5.8f, maxZoom: 18.5f);

            EditorSceneManager.SaveScene(scene, InteriorObservatorioPath);
            Debug.Log("[Perceptron] Interior_Observatorio.unity built.");
        }

        private static void BuildInteriorTallerScene(GameObject mitoPrefab, GameObject nimboPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(null);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();
            Mesh gearMesh = GetOrCreateFlatGearMesh("Mesh_FlatGear_8T", 0.55f, 0.42f, 0.16f, 0.14f, 8);
            Mesh torusMesh = GetOrCreateFlatTorusMesh("Mesh_FlatTorus_Orbit", 1.0f, 0.065f, 20, 6);

            Material matWoodOak   = GetMat("WallWood",   "#C99B68", 0.08f);
            Material matStoneMid  = GetMat("StoneMid",   "#9B9794", 0.08f);
            Material matStoneDark = GetMat("StoneDark",  "#6F727A", 0.08f);
            Material matWoodDark  = GetMat("WoodDark",   "#8B5634", 0.08f);
            Material matDarkMetal = GetMat("DarkMetal",  "#4A545E", 0.28f, 0.30f);
            Material matSilver    = GetMat("SilverMetal","#B4BFC8", 0.36f, 0.35f);
            Material matBrass     = GetMat("BrassGold",  "#D9A648", 0.32f, 0.28f);
            Material matPurple    = GetMat("RoofPurple", "#B85AB6", 0.10f);
            Material matAtomRed   = GetMat("AtomRed",    "#DE4735", 0.18f, 0f, "#8C2016");
            Material matLantern   = GetMat("LanternGlow","#FFBE48", 0.20f, 0f, "#E08A1E");
            Material matPortal    = GetMat("PortalGlow", "#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matHoloBlue  = GetTransparentMat("HoloScreen", new Color(0.36f, 0.88f, 1.00f, 0.62f), "#28B8E8");

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            BuildDetailedRoomShell(worldRoot.transform, 10.0f, 8.4f, matStoneMid, matStoneDark, matWoodDark, matWoodOak, matLantern, checkeredTiles: true, curtainMat: matPurple);

            // 1) Giant Kinetic 4-Gear Wall Mechanism on Back Wall!
            GameObject gearWall = new GameObject("Landmark_KineticGearWall");
            gearWall.transform.SetParent(worldRoot.transform, false);
            gearWall.transform.localPosition = new Vector3(-0.35f, 1.85f, 3.98f);
            CreateCustomMesh("Gear_XL", gearWall.transform, gearMesh, new Vector3(-0.95f,  0.10f, 0f), Vector3.one * 1.45f, matBrass).AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, 22f));
            CreateCustomMesh("Gear_M1", gearWall.transform, gearMesh, new Vector3( 0.28f,  0.42f, 0.04f), Vector3.one * 0.98f, matSilver).AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, -32f));
            CreateCustomMesh("Gear_M2", gearWall.transform, gearMesh, new Vector3( 1.25f, -0.10f, 0f), Vector3.one * 1.12f, matBrass).AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, 28f));
            CreateCustomMesh("Gear_S1", gearWall.transform, gearMesh, new Vector3(-1.95f, -0.45f, 0.04f), Vector3.one * 0.72f, matDarkMetal).AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, -40f));

            // 2) Glowing Synth-Forge & Capacitor Kiln (back-left corner)
            GameObject forge = new GameObject("Prop_SynthForge");
            forge.transform.SetParent(worldRoot.transform, false);
            forge.transform.localPosition = new Vector3(-3.65f, 0f, 2.55f);
            CreateBox("Hearth",   forge.transform, new Vector3(0f, 0.58f, 0f), new Vector3(1.65f, 1.16f, 1.45f), matDarkMetal, true);
            CreateBox("CoreGlow", forge.transform, new Vector3(0.45f, 0.62f,-0.45f), new Vector3(0.75f, 0.52f, 0.62f), matAtomRed, false);
            CreateBox("Hood",     forge.transform, new Vector3(0f, 1.62f, 0f), new Vector3(1.75f, 0.52f, 1.55f), matBrass, false);
            CreateCylinder("Flue",forge.transform, new Vector3(0f, 2.38f, 0f), new Vector3(0.56f, 0.58f, 0.56f), matDarkMetal, false);
            // Anvil in front of forge
            CreateBox("AnvilStump", forge.transform, new Vector3(1.15f, 0.28f, -1.05f), new Vector3(0.56f, 0.56f, 0.56f), matWoodDark, true);
            CreateBox("AnvilTop",   forge.transform, new Vector3(1.15f, 0.66f, -1.05f), new Vector3(0.84f, 0.22f, 0.36f), matSilver, false);

            // 3) Interactive Agent Evolution & Calibration Pod (back-right)
            GameObject evoPod = new GameObject("Interact_AgentEvolutionPod");
            evoPod.transform.SetParent(worldRoot.transform, false);
            evoPod.transform.localPosition = new Vector3(2.45f, 0f, 2.15f);
            CreateCylinder("PodBase",  evoPod.transform, new Vector3(0f, 0.16f, 0f), new Vector3(2.35f, 0.16f, 2.35f), matDarkMetal, false);
            CreateCylinder("PodStage", evoPod.transform, new Vector3(0f, 0.34f, 0f), new Vector3(1.75f, 0.06f, 1.75f), matPortal, false);
            GameObject halo = CreateCustomMesh("PodHalo", evoPod.transform, torusMesh, new Vector3(0f, 1.48f, 0f), Vector3.one * 0.92f, matBrass);
            halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("PodArch_L", evoPod.transform, new Vector3(-0.98f, 1.15f, 0f), new Vector3(0.18f, 1.85f, 0.24f), matDarkMetal, false);
            CreateBox("PodArch_R", evoPod.transform, new Vector3( 0.98f, 1.15f, 0f), new Vector3(0.18f, 1.85f, 0.24f), matDarkMetal, false);
            CreateBox("HoloReadout",evoPod.transform,new Vector3(-1.35f, 1.12f,-0.65f), new Vector3(0.85f, 0.58f, 0.06f), matHoloBlue, false, Quaternion.Euler(12f, 28f, 0f));
            CapsuleCollider epCol = evoPod.AddComponent<CapsuleCollider>();
            epCol.center = new Vector3(0f, 0.95f, 0f); epCol.radius = 1.15f; epCol.height = 1.9f;
            evoPod.AddComponent<DialogueInteractable>().Configure(
                "CÁMARA DE EVOLUCIÓN SINTÉTICA",
                "[A] Inspeccionar Cámara de Evolución",
                new[]
                {
                    "Taller de Ingeniería: aquí tus Agentes evolucionan de Núcleo -> Especialista (100 Afinidad) -> Maestro (300 Afinidad).",
                    "Próximamente podrás recolectar bobinas y engranajes en minijuegos dinámicos de ingeniería para potenciar sus habilidades. (+1 Plano de Engranajes)"
                },
                "taller_inspected_pod", "taller_inspected_pod",
                new[] { "Cámara lista: gana afinidad con Nimbo resolviendo desafíos STEAM y escaneando nodos ocultos." },
                2.85f, 2.35f, "plano_engranes", 1);

            // 4) Heavy Engineer Workbench & Supply Crates (mid-left / lower-right)
            GameObject bench = new GameObject("Prop_EngineerBench");
            bench.transform.SetParent(worldRoot.transform, false);
            bench.transform.localPosition = new Vector3(-3.35f, 0f, -1.35f);
            CreateBox("BenchBody", bench.transform, new Vector3(0f, 0.46f, 0f), new Vector3(1.15f, 0.92f, 2.45f), matWoodDark, true);
            CreateBox("BenchTop",  bench.transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.25f, 0.08f, 2.55f), matWoodOak, false);
            CreateCustomMesh("SpareGear", bench.transform, gearMesh, new Vector3(0.10f, 1.04f, -0.45f), Vector3.one * 0.48f, matBrass).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("Vise",      bench.transform, new Vector3(0.45f, 1.08f,  0.65f), new Vector3(0.32f, 0.24f, 0.32f), matDarkMetal, false);

            BuildCrateAndBarrelSet(worldRoot.transform, new Vector3(3.45f, 0f, -1.85f), -32f, matWoodOak, matWoodDark, matDarkMetal);

            BuildInteriorExitDoor(worldRoot.transform, new Vector3(0f, 0f, -3.75f), matWoodDark, matPortal,
                "[A] Salir a Plaza de la Ciencia", "PlazaDeLaCiencia", PlazaScenePath, "from_taller");

            Vector2[] roomPoly =
            {
                new Vector2(-4.25f, -3.45f),
                new Vector2( 4.25f, -3.45f),
                new Vector2( 4.25f,  3.45f),
                new Vector2(-4.25f,  3.45f)
            };
            SetupIslandSystems("TALLER DE INGENIERÍA", roomPoly, worldRoot.transform, new Vector3(0f, 0f, -2.35f), 0f,
                new Vector3(0f, 0.48f, 0f), 39f, 11.0f, mitoPrefab, nimboPrefab, solidBg: true, minZoom: 5.8f, maxZoom: 18.5f);

            EditorSceneManager.SaveScene(scene, InteriorTallerPath);
            Debug.Log("[Perceptron] Interior_Taller.unity built.");
        }

        private static void BuildInteriorInvernaderoScene(GameObject mitoPrefab, GameObject nimboPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(null);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();

            Material matTileLight  = GetMat("LabTileLight","#D6DDD6", 0.10f);
            Material matMossTile   = GetMat("GrassLush",   "#86C232", 0.08f);
            Material matLabGreen   = GetMat("LabGreen",    "#6AA154", 0.09f);
            Material matLabWall    = GetMat("LabWall",     "#DCE2D4", 0.06f);
            Material matWoodDark   = GetMat("WoodDark",    "#8B5634", 0.08f);
            Material matWoodOak    = GetMat("WallWood",    "#C99B68", 0.08f);
            Material matStoneMid   = GetMat("StoneMid",    "#9B9794", 0.07f);
            Material matWaterCyan  = GetMat("WaterCyan",   "#36D6FF", 0.25f, 0f, "#1EA6D9");
            Material matPortal     = GetMat("PortalGlow",  "#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matBushMid    = GetMat("BushMid",     "#67A330", 0.08f);
            Material matBushDark   = GetMat("BushDark",    "#477D26", 0.08f);
            Material matPotionPink = GetMat("PotionPink",  "#E356CC", 0.20f, 0f, "#A62890");
            Material matPotionGrn  = GetMat("PotionGreen", "#5BE64C", 0.20f, 0f, "#2EA825");
            Material matRoofCoral  = GetMat("RoofCoral",   "#E87643", 0.10f);
            Material matLantern    = GetMat("LanternGlow", "#FFBE48", 0.20f, 0f, "#E08A1E");
            Material matBrass      = GetMat("BrassGold",   "#D9A648", 0.28f, 0.25f);
            Material matHoloBlue   = GetTransparentMat("HoloScreen", new Color(0.36f, 0.88f, 1.00f, 0.62f), "#28B8E8");
            Material matSunbeam    = GetTransparentMat("SunbeamGlow", new Color(1.00f, 0.94f, 0.72f, 0.16f), "#FFE89A");

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            BuildDetailedRoomShell(worldRoot.transform, 10.2f, 8.6f, matTileLight, matStoneMid, matLabGreen, matLabWall, matWaterCyan, checkeredTiles: true, sunbeamMat: matSunbeam);

            // 1) Central Crystal-Irrigation Water Canal + Walkable Wooden Footbridge!
            GameObject canal = new GameObject("Prop_IrrigationCanal");
            canal.transform.SetParent(worldRoot.transform, false);
            CreateBox("WaterStream", canal.transform, new Vector3(0f, 0.022f, 0.45f), new Vector3(9.4f, 0.024f, 1.05f), matWaterCyan, false);
            CreateBox("Curb_N",      canal.transform, new Vector3(0f, 0.055f, 1.02f), new Vector3(9.4f, 0.08f, 0.16f), matStoneMid, false);
            CreateBox("Curb_S",      canal.transform, new Vector3(0f, 0.055f,-0.12f), new Vector3(9.4f, 0.08f, 0.16f), matStoneMid, false);
            // Center wooden footbridge so Mito walks straight over the stream!
            CreateBox("BridgeDeck",  canal.transform, new Vector3(0f, 0.085f, 0.45f), new Vector3(2.15f, 0.06f, 1.48f), matWoodOak, false);
            CreateBox("BridgeRailL", canal.transform, new Vector3(-1.02f, 0.38f, 0.45f), new Vector3(0.10f, 0.56f, 1.42f), matWoodDark, false);
            CreateBox("BridgeRailR", canal.transform, new Vector3( 1.02f, 0.38f, 0.45f), new Vector3(0.10f, 0.56f, 1.42f), matWoodDark, false);

            // 2) 3 Raised Biome Botanical & Data-Crystal Terrarium Beds!
            BuildBiomeTerrariumBed(worldRoot.transform, "Terrarium_BosqueDatos",  new Vector3(-2.85f, 0f,  2.55f), icoMesh, matWoodDark, matMossTile, matBushMid, matPotionGrn, matLantern);
            BuildBiomeTerrariumBed(worldRoot.transform, "Terrarium_ValleGlacial", new Vector3(-2.85f, 0f, -1.45f), icoMesh, matWoodDark, matMossTile, matBushDark, matPortal, matPotionPink);
            BuildBiomeTerrariumBed(worldRoot.transform, "Terrarium_IslaTermica",  new Vector3( 2.85f, 0f, -1.45f), icoMesh, matWoodDark, matMossTile, matBushMid, matRoofCoral, matLantern);

            // 3) Interactive Bio-Diversity & Distillation Station (top-right)
            GameObject bioLab = new GameObject("Interact_BioDiversityStation");
            bioLab.transform.SetParent(worldRoot.transform, false);
            bioLab.transform.localPosition = new Vector3(2.55f, 0f, 2.55f);
            CreateBox("Counter",   bioLab.transform, new Vector3(0f, 0.48f, 0f), new Vector3(2.55f, 0.96f, 1.18f), matStoneMid, false);
            CreateBox("TopSlab",   bioLab.transform, new Vector3(0f, 0.99f, 0f), new Vector3(2.65f, 0.07f, 1.26f), matLabGreen, false);
            CreateCylinder("VatPink",  bioLab.transform, new Vector3(-0.78f, 1.38f, 0.10f), new Vector3(0.56f, 0.36f, 0.56f), matPotionPink, false);
            CreateCylinder("VatGreen", bioLab.transform, new Vector3(-0.08f, 1.44f, 0.14f), new Vector3(0.62f, 0.42f, 0.62f), matPotionGrn, false);
            CreateCylinder("CoilPipe", bioLab.transform, new Vector3(-0.42f, 1.86f, 0.12f), new Vector3(0.10f, 0.38f, 0.72f), matBrass, false, Quaternion.Euler(0f, 0f, 90f));
            CreateBox("HoloPanel", bioLab.transform, new Vector3( 0.78f, 1.38f, 0.05f), new Vector3(0.86f, 0.56f, 0.06f), matHoloBlue, false, Quaternion.Euler(-10f, -15f, 0f));
            BoxCollider blCol = bioLab.AddComponent<BoxCollider>();
            blCol.center = new Vector3(0f, 0.75f, 0f); blCol.size = new Vector3(2.68f, 1.50f, 1.28f);
            bioLab.AddComponent<DialogueInteractable>().Configure(
                "ESTACIÓN DE BIODIVERSIDAD DE DATOS",
                "[A] Analizar Cultivos de Regiones",
                new[]
                {
                    "Invernadero Científico: aquí cultivamos cristales y flora de distintas islas (Pradera, Bosque, Glaciar y Volcán).",
                    "Cuando NEXO ignoró las islas periféricas, sus recomendaciones fallaron fuera de la Plaza. ¡La diversidad de muestras protege a todo el Archipiélago! (+1 Semilla de Biodatos)"
                },
                "invernadero_analyzed_biodata", "invernadero_analyzed_biodata",
                new[] { "Los cultivos confirman que cada isla aporta condiciones únicas indispensables para restaurar la Red Raíz." },
                2.85f, 2.35f, "semilla_biodatos", 1);

            BuildIndoorPottedPlant(worldRoot.transform, new Vector3(-4.15f, 0f, -2.95f), icoMesh, matRoofCoral, matBushMid);
            BuildIndoorPottedPlant(worldRoot.transform, new Vector3( 4.15f, 0f, -2.95f), icoMesh, matRoofCoral, matBushMid);

            BuildInteriorExitDoor(worldRoot.transform, new Vector3(0f, 0f, -3.85f), matWoodDark, matPortal,
                "[A] Salir a Plaza de la Ciencia", "PlazaDeLaCiencia", PlazaScenePath, "from_invernadero");

            Vector2[] roomPoly =
            {
                new Vector2(-4.35f, -3.55f),
                new Vector2( 4.35f, -3.55f),
                new Vector2( 4.35f,  3.55f),
                new Vector2(-4.35f,  3.55f)
            };
            SetupIslandSystems("LABORATORIO-INVERNADERO", roomPoly, worldRoot.transform, new Vector3(0f, 0f, -2.45f), 0f,
                new Vector3(0f, 0.48f, 0f), 39f, 11.2f, mitoPrefab, nimboPrefab, solidBg: true, minZoom: 5.8f, maxZoom: 18.5f);

            EditorSceneManager.SaveScene(scene, InteriorInvernaderoPath);
            Debug.Log("[Perceptron] Interior_Invernadero.unity built.");
        }

        private static void BuildBiomeTerrariumBed(
            Transform parent, string name, Vector3 pos, Mesh icoMesh,
            Material frameWood, Material soilGreen, Material foliageMat, Material crystalMat, Material bloomMat)
        {
            GameObject bed = new GameObject(name);
            bed.transform.SetParent(parent, false);
            bed.transform.localPosition = pos;
            CreateBox("PlanterBox", bed.transform, new Vector3(0f, 0.28f, 0f), new Vector3(2.35f, 0.56f, 1.35f), frameWood, true);
            CreateBox("MossSoil",   bed.transform, new Vector3(0f, 0.58f, 0f), new Vector3(2.15f, 0.06f, 1.15f), soilGreen, false);
            CreateCustomMesh("Shrub_1", bed.transform, icoMesh, new Vector3(-0.62f, 0.82f, 0.08f), new Vector3(0.56f, 0.46f, 0.52f), foliageMat);
            CreateCustomMesh("Shrub_2", bed.transform, icoMesh, new Vector3( 0.58f, 0.78f,-0.12f), new Vector3(0.48f, 0.40f, 0.46f), foliageMat);
            CreateCustomMesh("BioCrystal", bed.transform, icoMesh, new Vector3(0.02f, 0.92f, 0.05f), new Vector3(0.28f, 0.52f, 0.28f), crystalMat);
            CreateSphere("Bloom_A", bed.transform, new Vector3(-0.35f, 0.72f, -0.26f), Vector3.one * 0.15f, bloomMat);
            CreateSphere("Bloom_B", bed.transform, new Vector3( 0.36f, 0.72f,  0.28f), Vector3.one * 0.15f, bloomMat);
        }

        // =========================================================================
        // 6) ISLAND BUILDER GENERATOR (PER-026 — Data-Driven IslandConfigSO -> Scene)
        // =========================================================================

        public static string BuildIslandSceneFromConfig(IslandConfigSO config, bool registerInBuildSettings = false)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            Directory.CreateDirectory(MatsFolder);
            Directory.CreateDirectory(MeshesFolder);
            Directory.CreateDirectory("Assets/_Scenes");

            string safeSceneName = string.IsNullOrWhiteSpace(config.sceneName) ? "NuevaIsla" : config.sceneName.Trim();
            string scenePath = $"Assets/_Scenes/{safeSceneName}.unity";

            Material skyMat = CreateOrUpdateSkyGradientMaterial();
            GameObject mitoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/Prefab_Mito_3D.prefab") ?? ImportAndBuildMitoPrefab();
            GameObject nimboPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/Prefab_Agent_Nimbo.prefab") ?? BuildProvisionalNimboPrefab();
            GameObject[] treePrefabs = ImportAndBuildTreePrefabs();
            GameObject[] cloudPrefabs = ImportAndBuildCloudPrefabs();
            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFloatingIslandLighting(skyMat);

            (Mesh grassTop, Mesh cliffUpper, Mesh cliffMid, Mesh cliffDeep, Vector2[] walkablePoly) =
                GetOrCreateFloatingIslandMeshes(safeSceneName, config.islandRadiusMeters, config.cliffDepthMeters);

            (string grassHex, string cliffHex) = GetBiomePalette(config.biome);
            Material matGrass = GetMat($"Grass_{config.biome}", grassHex, 0.08f);
            Material matUpper = GetMat($"CliffU_{config.biome}", cliffHex, 0.05f);
            Material matMid   = GetMat("DirtMid",   "#694530", 0.05f);
            Material matDeep  = GetMat("DirtDeep",  "#4C3122", 0.05f);
            Material matStoneL= GetMat("StoneLight","#C4BEB5", 0.07f);
            Material matStoneD= GetMat("StoneDark", "#6F727A", 0.08f);
            Material matGlow  = GetMat("PortalGlow","#8DF2FF", 0.20f, 0f, "#38C8FF");
            Material matWoodD = GetMat("WoodDark",  "#8B5634", 0.08f);
            Material matWoodL = GetMat("WallWood",  "#C99B68", 0.08f);

            GameObject worldRoot = new GameObject("Diorama_WorldRoot");
            GameObject islandRoot = new GameObject("FloatingIsland_Terrain");
            islandRoot.transform.SetParent(worldRoot.transform, false);
            CreateCustomMesh("Island_GrassTop",   islandRoot.transform, grassTop,   Vector3.zero, Vector3.one, matGrass);
            CreateCustomMesh("Island_CliffUpper", islandRoot.transform, cliffUpper, Vector3.zero, Vector3.one, matUpper);
            CreateCustomMesh("Island_CliffMid",   islandRoot.transform, cliffMid,   Vector3.zero, Vector3.one, matMid);
            CreateCustomMesh("Island_CliffDeep",  islandRoot.transform, cliffDeep,  Vector3.zero, Vector3.one, matDeep);

            BuildMeadowGroundDetails(worldRoot.transform, icoMesh, isPlaza: false);

            float portalR = Mathf.Max(4.2f, config.islandRadiusMeters - 2.6f);
            if (config.connectNorth)
                BuildPortalAndBridge(worldRoot.transform, new Vector3(0f, 0f, portalR), 0f, matStoneL, matStoneD, matGlow, matWoodD, matWoodL, "[A] Viajar a Plaza de la Ciencia", "PlazaDeLaCiencia", PlazaScenePath);
            if (config.connectSouth)
                BuildPortalAndBridge(worldRoot.transform, new Vector3(0f, 0f, -portalR), 180f, matStoneL, matStoneD, matGlow, matWoodD, matWoodL, "[A] Viajar al Sur", "PlazaDeLaCiencia", PlazaScenePath);
            if (config.connectEast)
                BuildPortalAndBridge(worldRoot.transform, new Vector3(portalR, 0f, 0f), 90f, matStoneL, matStoneD, matGlow, matWoodD, matWoodL, "[A] Viajar al Este", "PlazaDeLaCiencia", PlazaScenePath);
            if (config.connectWest)
                BuildPortalAndBridge(worldRoot.transform, new Vector3(-portalR, 0f, 0f), -90f, matStoneL, matStoneD, matGlow, matWoodD, matWoodL, "[A] Viajar al Oeste", "PlazaDeLaCiencia", PlazaScenePath);

            GameObject natureRoot = new GameObject($"Nature_{safeSceneName}");
            natureRoot.transform.SetParent(worldRoot.transform, false);
            float treeR = Mathf.Max(3.5f, config.islandRadiusMeters - 2.8f);
            for (int i = 0; i < 4; i++)
            {
                float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                PlacePrefab(GetPrefab(treePrefabs, i % 4), natureRoot.transform, $"Tree_{i + 1}",
                    new Vector3(Mathf.Cos(ang) * treeR, 0f, Mathf.Sin(ang) * treeR), i * 35f, 0.95f);
            }

            PlaceSkyCloudsRing(cloudPrefabs);
            SetupIslandSystems(
                string.IsNullOrWhiteSpace(config.displayNameSpanish) ? safeSceneName.ToUpperInvariant() : config.displayNameSpanish,
                walkablePoly, worldRoot.transform, Vector3.zero, 0f,
                new Vector3(0f, -0.85f, 0f), 37f, Mathf.Clamp(config.islandRadiusMeters * 1.78f, 13.5f, 20f),
                mitoPrefab, nimboPrefab);

            EditorSceneManager.SaveScene(scene, scenePath);

            if (registerInBuildSettings)
            {
                var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => string.Equals(s.path, scenePath, StringComparison.OrdinalIgnoreCase)))
                {
                    int insertIdx = list.FindIndex(s => string.Equals(s.path, PersistentCorePath, StringComparison.OrdinalIgnoreCase));
                    var entry = new EditorBuildSettingsScene(scenePath, true);
                    if (insertIdx >= 0) list.Insert(insertIdx, entry);
                    else list.Add(entry);
                    EditorBuildSettings.scenes = list.ToArray();
                }
            }

            AssetDatabase.SaveAssets();
            return scenePath;
        }

        private static (string grassHex, string cliffHex) GetBiomePalette(IslandBiome biome)
        {
            switch (biome)
            {
                case IslandBiome.DataForest:      return ("#58B86A", "#6E4F3A");
                case IslandBiome.VectorMountains: return ("#8FB668", "#7A7E85");
                case IslandBiome.GlacialValley:   return ("#BCECF5", "#6B8BA4");
                case IslandBiome.ThermalIsland:   return ("#D98A4E", "#5C3A2E");
                case IslandBiome.SynapticIsland:  return ("#7E6AD6", "#4A3F6E");
                case IslandBiome.NoiseZone:       return ("#6D7682", "#3B4048");
                default:                          return ("#A4D43B", "#875E42");
            }
        }

        // =========================================================================
        // SHARED ISLAND SETUP & LANDMARK BUILDERS
        // =========================================================================

        private static void SetupIslandSystems(
            string displayName, Vector2[] walkablePoly, Transform worldRoot,
            Vector3 spawnPos, float spawnYaw, Vector3 camFocus, float camPitch, float camDist,
            GameObject mitoPrefab, GameObject nimboPrefab,
            bool solidBg = false, float minZoom = 6.5f, float maxZoom = 28.0f)
        {
            GameObject anchorGo = new GameObject("DioramaCameraRig_Anchor");
            DioramaCameraRig anchor = anchorGo.AddComponent<DioramaCameraRig>();
            anchor.Configure(camFocus, camPitch, 0f, camDist, minZoom, maxZoom, solidBg: solidBg, bgColor: new Color(0.035f, 0.075f, 0.115f, 1f));

            GameObject boundsGo = new GameObject("IslandWalkableBounds");
            IslandWalkableBounds bounds = boundsGo.AddComponent<IslandWalkableBounds>();
            bounds.ConfigurePolygon(displayName, walkablePoly, 0f);

            CreateSpawnMarker(worldRoot, "Spawn_Default", spawnPos, spawnYaw, "default");

            GameObject mito = mitoPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(mitoPrefab, worldRoot)
                : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mito.name = "Hero_Mito_3D";
            mito.transform.localPosition = spawnPos;
            mito.transform.localRotation = Quaternion.Euler(0f, spawnYaw, 0f);

            // Nimbo follower instance (automatically appears once acquired!)
            if (nimboPrefab != null)
            {
                GameObject follower = (GameObject)PrefabUtility.InstantiatePrefab(nimboPrefab, worldRoot);
                follower.name = "Follower_Nimbo";
                follower.transform.localPosition = spawnPos + new Vector3(-1.25f, 1.20f, -0.95f);
                follower.AddComponent<AgentFollowerController>().Configure(AgentId.Nimbo, mito.transform);
            }

            GameObject ctrlGo = new GameObject("MitoPlayerController");
            ctrlGo.AddComponent<MitoPlayerController>().Configure(anchor, bounds, worldRoot, mito.transform);
        }

        private static void CreateSpawnMarker(Transform parent, string goName, Vector3 pos, float yaw, string spawnId = "from_aldea")
        {
            GameObject spawnGo = new GameObject(goName);
            spawnGo.transform.SetParent(parent, false);
            spawnGo.transform.localPosition = pos;
            spawnGo.AddComponent<SpawnPointMarker>().Configure(spawnId, yaw);
        }

        private static void BuildDoorStepTrigger(
            Transform parent, string name, Vector3 pos, float yaw, Material stepMat,
            string prompt, string targetSceneName, string targetScenePath, string targetSpawnId, string flagOnEnter)
        {
            GameObject door = new GameObject(name);
            door.transform.SetParent(parent, false);
            door.transform.localPosition = pos;
            door.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Material trimMat = GetMat("WoodDark", "#8B5634", 0.08f);
            CreateBox("DoorBorder", door.transform, new Vector3(0f, 0.024f, 0f), new Vector3(1.50f, 0.036f, 1.05f), trimMat, false);
            CreateBox("DoorMat",    door.transform, new Vector3(0f, 0.042f, 0f), new Vector3(1.26f, 0.038f, 0.85f), stepMat, false);
            BoxCollider col = door.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.65f, 0f);
            col.size = new Vector3(1.45f, 1.3f, 1.05f);
            door.AddComponent<PortalInteractable>().Configure(prompt, targetSceneName, targetScenePath, targetSpawnId, 2.45f, 2.25f, flagOnEnter: flagOnEnter);
        }

        private static void BuildDetailedRoomShell(
            Transform parent, float width, float depth,
            Material floorPrimary, Material floorSecondary, Material trimMat, Material wallMat, Material windowGlowMat,
            bool checkeredTiles, Material curtainMat = null, Material sunbeamMat = null)
        {
            GameObject room = new GameObject("Interior_CutawayShell");
            room.transform.SetParent(parent, false);
            CreateBox("Floor_SubBase", room.transform, new Vector3(0f, -0.26f, 0f), new Vector3(width + 0.48f, 0.36f, depth + 0.48f), trimMat, false);
            CreateBox("Floor_Core",    room.transform, new Vector3(0f, -0.06f, 0f), new Vector3(width, 0.12f, depth), floorPrimary, false);

            // Detailed Plank (with cross-grooves) or Checkered Tile surface!
            if (checkeredTiles)
            {
                int cols = 7, rows = 6;
                float cw = (width - 0.3f) / cols, cd = (depth - 0.3f) / rows;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float x = -width * 0.5f + 0.15f + (c + 0.5f) * cw;
                        float z = -depth * 0.5f + 0.15f + (r + 0.5f) * cd;
                        Material tm = (r + c) % 2 == 0 ? floorPrimary : floorSecondary;
                        CreateBox($"Tile_{r}_{c}", room.transform, new Vector3(x, 0.008f, z), new Vector3(cw * 0.96f, 0.014f, cd * 0.96f), tm, false);
                    }
                }
            }
            else
            {
                int planks = 14;
                float pw = (width - 0.2f) / planks;
                for (int i = 0; i < planks; i++)
                {
                    float x = -width * 0.5f + 0.1f + (i + 0.5f) * pw;
                    Material pm = i % 2 == 0 ? floorPrimary : floorSecondary;
                    CreateBox($"Plank_{i}", room.transform, new Vector3(x, 0.008f, 0f), new Vector3(pw * 0.95f, 0.015f, depth - 0.2f), pm, false);
                }
            }

            float wallH = 3.05f;
            // Back wall (+Z) & Left wall (-X) cutaway with wainscoting, vertical battens, exposed ceiling rafters & glowing windows!
            CreateBox("Wall_Back",       room.transform, new Vector3(0f, wallH * 0.5f, depth * 0.5f + 0.12f), new Vector3(width + 0.28f, wallH, 0.24f), wallMat, true);
            CreateBox("Wainscot_Back",   room.transform, new Vector3(0f, 0.40f, depth * 0.5f - 0.01f), new Vector3(width, 0.80f, 0.06f), trimMat, false);
            CreateBox("Baseboard_Back",  room.transform, new Vector3(0f, 0.08f, depth * 0.5f - 0.04f), new Vector3(width, 0.16f, 0.10f), trimMat, false);
            CreateBox("Crown_Back",      room.transform, new Vector3(0f, wallH - 0.08f, depth * 0.5f - 0.02f), new Vector3(width + 0.28f, 0.18f, 0.30f), trimMat, false);

            CreateBox("Wall_Left",       room.transform, new Vector3(-width * 0.5f - 0.12f, wallH * 0.5f, 0f), new Vector3(0.24f, wallH, depth), wallMat, true);
            CreateBox("Wainscot_Left",   room.transform, new Vector3(-width * 0.5f + 0.01f, 0.40f, 0f), new Vector3(0.06f, 0.80f, depth), trimMat, false);
            CreateBox("Baseboard_Left",  room.transform, new Vector3(-width * 0.5f + 0.04f, 0.08f, 0f), new Vector3(0.10f, 0.16f, depth), trimMat, false);
            CreateBox("Crown_Left",      room.transform, new Vector3(-width * 0.5f + 0.02f, wallH - 0.08f, 0f), new Vector3(0.30f, 0.18f, depth), trimMat, false);

            // Exposed cutaway ceiling stub rafters along back wall
            for (int rf = -2; rf <= 2; rf++)
            {
                CreateBox($"Rafter_{rf}", room.transform, new Vector3(rf * (width * 0.19f), wallH - 0.12f, depth * 0.5f - 0.55f), new Vector3(0.14f, 0.16f, 1.15f), trimMat, false);
            }

            CreateBox("Pillar_CornerNW", room.transform, new Vector3(-width * 0.5f - 0.04f, wallH * 0.5f, depth * 0.5f + 0.04f), new Vector3(0.38f, wallH + 0.12f, 0.38f), trimMat, false);
            CreateBox("Pillar_CornerNE", room.transform, new Vector3( width * 0.5f + 0.04f, wallH * 0.5f, depth * 0.5f + 0.04f), new Vector3(0.34f, wallH + 0.12f, 0.34f), trimMat, false);
            CreateBox("Pillar_CornerSW", room.transform, new Vector3(-width * 0.5f - 0.04f, wallH * 0.5f,-depth * 0.5f - 0.04f), new Vector3(0.34f, wallH + 0.12f, 0.34f), trimMat, false);
            CreateBox("Trim_Right",      room.transform, new Vector3( width * 0.5f + 0.08f, 0.20f, 0f), new Vector3(0.18f, 0.40f, depth), trimMat, true);
            CreateBox("Trim_Front",      room.transform, new Vector3(0f, 0.12f, -depth * 0.5f - 0.08f), new Vector3(width + 0.32f, 0.24f, 0.16f), trimMat, false);

            // Glowing Mullioned Window on Left Wall (+ Curtains & Sunbeam if provided)
            GameObject winL = new GameObject("Window_LeftWall");
            winL.transform.SetParent(room.transform, false);
            winL.transform.localPosition = new Vector3(-width * 0.5f + 0.03f, 1.88f, 2.05f);
            CreateBox("Frame",   winL.transform, Vector3.zero, new Vector3(0.10f, 1.15f, 1.48f), trimMat, false);
            CreateBox("Sill",    winL.transform, new Vector3(0.08f, -0.58f, 0f), new Vector3(0.18f, 0.08f, 1.62f), trimMat, false);
            CreateBox("Glass",   winL.transform, new Vector3(0.02f, 0f, 0f), new Vector3(0.05f, 0.96f, 1.28f), windowGlowMat, false);
            CreateBox("MullionV",winL.transform, new Vector3(0.05f, 0f, 0f), new Vector3(0.05f, 0.98f, 0.08f), trimMat, false);
            CreateBox("MullionH",winL.transform, new Vector3(0.05f, 0f, 0f), new Vector3(0.05f, 0.08f, 1.30f), trimMat, false);
            if (curtainMat != null)
            {
                CreateBox("Curtain_N", winL.transform, new Vector3(0.09f, -0.02f,  0.66f), new Vector3(0.08f, 1.18f, 0.26f), curtainMat, false);
                CreateBox("Curtain_S", winL.transform, new Vector3(0.09f, -0.02f, -0.66f), new Vector3(0.08f, 1.18f, 0.26f), curtainMat, false);
            }
            if (sunbeamMat != null)
            {
                CreateBox("Sunbeam_Floor", room.transform, new Vector3(-width * 0.5f + 1.35f, 0.038f, 2.05f), new Vector3(1.85f, 0.008f, 1.32f), sunbeamMat, false);
            }
        }

        private static void BuildInteriorExitDoor(
            Transform parent, Vector3 pos, Material frameMat, Material matGlow,
            string prompt, string targetSceneName, string targetScenePath, string targetSpawnId)
        {
            GameObject exit = new GameObject("Door_ExitToIsland");
            exit.transform.SetParent(parent, false);
            exit.transform.localPosition = pos;
            CreateBox("ExitMat",   exit.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.85f, 0.05f, 1.05f), frameMat, false);
            CreateBox("ExitGlow",  exit.transform, new Vector3(0f, 0.065f, -0.26f), new Vector3(1.48f, 0.04f, 0.28f), matGlow, false);
            CreateBox("Threshold", exit.transform, new Vector3(-0.96f, 0.28f, -0.35f), new Vector3(0.22f, 0.56f, 0.22f), frameMat, false);
            CreateBox("ThreshR",   exit.transform, new Vector3( 0.96f, 0.28f, -0.35f), new Vector3(0.22f, 0.56f, 0.22f), frameMat, false);
            BoxCollider col = exit.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.65f, 0f);
            col.size = new Vector3(1.85f, 1.3f, 1.1f);
            exit.AddComponent<PortalInteractable>().Configure(prompt, targetSceneName, targetScenePath, targetSpawnId, 2.45f, 2.05f);
        }

        private static void BuildIndoorPottedPlant(Transform parent, Vector3 pos, Mesh icoMesh, Material potMat, Material leafMat)
        {
            GameObject p = new GameObject("Prop_PottedPlant");
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            CreateCylinder("Pot", p.transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.52f, 0.26f, 0.52f), potMat, true);
            CreateCustomMesh("Foliage_1", p.transform, icoMesh, new Vector3(0f, 0.72f, 0f), new Vector3(0.56f, 0.48f, 0.56f), leafMat);
            CreateCustomMesh("Foliage_2", p.transform, icoMesh, new Vector3(0.14f, 0.98f, -0.06f), new Vector3(0.36f, 0.34f, 0.36f), leafMat);
        }

        private static void BuildMeadowGroundDetails(Transform parent, Mesh icoMesh, bool isPlaza)
        {
            GameObject groundDecor = new GameObject("Ground_MeadowDetails");
            groundDecor.transform.SetParent(parent, false);

            Material matLush    = GetMat("GrassLush",   "#86C232", 0.08f);
            Material matSunlit  = GetMat("GrassSunlit", "#B9E34E", 0.08f);
            Material matCoral   = GetMat("RoofCoral",   "#E87643", 0.10f);
            Material matYellow  = GetMat("LanternGlow", "#FFBE48", 0.15f);
            Material matPink    = GetMat("PotionPink",  "#E356CC", 0.14f);
            Material matCyan    = GetMat("WaterCyan",   "#36D6FF", 0.14f);

            // Soft layered organic grass patches (break up flat green polygon with zero extra colliders!)
            (Vector3 pos, float sx, float sz, float yaw, bool sunlit)[] patches = isPlaza
                ? new[]
                {
                    (new Vector3(-4.8f, 0.009f, -4.1f), 2.8f, 2.1f,  25f, false),
                    (new Vector3( 4.6f, 0.009f,  2.8f), 2.5f, 1.9f, -30f, true),
                    (new Vector3(-3.6f, 0.010f,  5.2f), 2.6f, 2.0f,  15f, true),
                    (new Vector3( 1.9f, 0.009f, -5.8f), 2.9f, 2.1f, -18f, false),
                    (new Vector3(-6.2f, 0.010f,  0.4f), 2.2f, 2.6f,  42f, false)
                }
                : new[]
                {
                    (new Vector3(-4.6f, 0.009f, -2.6f), 3.1f, 2.4f,  18f, false),
                    (new Vector3(-3.4f, 0.010f,  3.6f), 2.8f, 2.1f, -28f, true),
                    (new Vector3( 3.9f, 0.009f,  2.8f), 3.0f, 2.3f,  35f, true),
                    (new Vector3( 3.4f, 0.010f, -4.6f), 2.7f, 2.0f, -15f, false),
                    (new Vector3(-1.9f, 0.009f, -4.9f), 2.5f, 1.9f,  40f, true),
                    (new Vector3( 5.2f, 0.010f, -0.4f), 2.3f, 2.5f, -38f, false)
                };

            for (int i = 0; i < patches.Length; i++)
            {
                var p = patches[i];
                GameObject patch = CreateCylinder($"GrassPatch_{i + 1}", groundDecor.transform, p.pos,
                    new Vector3(p.sx, 0.008f, p.sz), p.sunlit ? matSunlit : matLush, false, Quaternion.Euler(0f, p.yaw, 0f));
            }

            // Wildflower clusters dotting the meadow
            Material[] petals = { matCoral, matYellow, matPink, matCyan };
            Vector3[] flowerSpots = isPlaza
                ? new[] { new Vector3(-3.9f,0,-3.4f), new Vector3(-5.1f,0,2.8f), new Vector3(4.4f,0,3.2f), new Vector3(2.2f,0,-5.3f), new Vector3(-1.2f,0,5.6f) }
                : new[] { new Vector3(-3.2f,0,-2.1f), new Vector3(-4.9f,0,1.6f), new Vector3(2.9f,0,3.4f), new Vector3(4.4f,0,-1.1f), new Vector3(-1.6f,0,-4.2f), new Vector3(1.8f,0,4.5f), new Vector3(-3.4f,0,4.8f) };

            for (int i = 0; i < flowerSpots.Length; i++)
            {
                GameObject tuft = new GameObject($"Wildflowers_{i + 1}");
                tuft.transform.SetParent(groundDecor.transform, false);
                tuft.transform.localPosition = flowerSpots[i];
                CreateCustomMesh("Leaves", tuft.transform, icoMesh, new Vector3(0f, 0.06f, 0f), new Vector3(0.42f, 0.12f, 0.42f), matLush);
                for (int b = 0; b < 3; b++)
                {
                    float a = (b * 120f + i * 25f) * Mathf.Deg2Rad;
                    CreateSphere($"Bloom_{b}", tuft.transform,
                        new Vector3(Mathf.Cos(a) * 0.14f, 0.15f, Mathf.Sin(a) * 0.14f),
                        Vector3.one * 0.11f, petals[(i + b) % petals.Length]);
                }
            }

            // 3D Grass Blade Tufts & Spotted Mushroom Rings across the lawn (zero colliders, GPU instanced!)
            Material matForest = GetMat("BushDark",  "#477D26", 0.08f);
            Material matRedCap = GetMat("AtomRed",   "#DE4735", 0.12f);
            Material matStem   = GetMat("WallCream", "#F0D6A8", 0.08f);

            int tuftCount = 24;
            for (int t = 0; t < tuftCount; t++)
            {
                float ang = (t * 137.5f) * Mathf.Deg2Rad;
                float r = 2.6f + (t % 5) * 1.15f;
                Vector3 tp = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                if (Mathf.Abs(tp.x) < 1.25f || Mathf.Abs(tp.z + 0.5f) < 1.25f) continue;

                GameObject blades = new GameObject($"GrassBlades_{t}");
                blades.transform.SetParent(groundDecor.transform, false);
                blades.transform.localPosition = tp;
                Material bm = t % 3 == 0 ? matSunlit : (t % 2 == 0 ? matLush : matForest);
                for (int k = 0; k < 3; k++)
                {
                    float ka = k * 120f + t * 19f;
                    CreateBox($"B_{k}", blades.transform,
                        new Vector3(Mathf.Cos(ka * Mathf.Deg2Rad) * 0.08f, 0.11f, Mathf.Sin(ka * Mathf.Deg2Rad) * 0.08f),
                        new Vector3(0.055f, 0.24f, 0.035f), bm, false, Quaternion.Euler(16f, ka, 10f));
                }
            }

            Vector3[] mushSpots = isPlaza
                ? new[] { new Vector3(-6.1f, 0f, 0.8f), new Vector3(-1.2f, 0f, 6.1f), new Vector3(5.2f, 0f, 3.5f) }
                : new[] { new Vector3(-5.5f, 0f, -2.1f), new Vector3(-3.3f, 0f, -5.2f), new Vector3(5.3f, 0f, 0.6f), new Vector3(-5.2f, 0f, 3.6f) };
            for (int m = 0; m < mushSpots.Length; m++)
            {
                GameObject mr = new GameObject($"Mushrooms_{m + 1}");
                mr.transform.SetParent(groundDecor.transform, false);
                mr.transform.localPosition = mushSpots[m];
                for (int c = 0; c < 3; c++)
                {
                    float s = 0.75f + c * 0.22f;
                    Vector3 off = new Vector3((c - 1) * 0.22f, 0f, (c % 2) * 0.16f);
                    CreateCylinder($"Stem_{c}", mr.transform, off + new Vector3(0f, 0.09f * s, 0f), new Vector3(0.09f * s, 0.09f * s, 0.09f * s), matStem, false);
                    CreateSphere($"Cap_{c}",    mr.transform, off + new Vector3(0f, 0.19f * s, 0f), new Vector3(0.24f * s, 0.12f * s, 0.24f * s), matRedCap);
                }
            }
        }

        private static void BuildIslandCliffAndEdgeDetails(
            Transform parent, Mesh icoMesh, float islandRadius,
            Material cliffUpperMat, Material cliffMidMat, Material mossLightMat, Material vineDarkMat, Material crystalGlowMat)
        {
            GameObject cliffRoot = new GameObject("Island_CliffAndIsletDetails");
            cliffRoot.transform.SetParent(parent, false);

            // 1) Exposed cliff rock outcrops & hanging mossy vine cascades around the 12-sided island perimeter
            for (int i = 0; i < 10; i++)
            {
                float a = (i / 10f) * Mathf.PI * 2f + 0.22f;
                float rimR = islandRadius + 0.08f;
                Vector3 rimDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

                // Jutting cliff outcrop boulder
                GameObject outcrop = CreateCustomMesh($"CliffOutcrop_{i}", cliffRoot.transform, icoMesh,
                    rimDir * (rimR - 0.35f) + new Vector3(0f, -1.15f - (i % 3) * 0.85f, 0f),
                    new Vector3(1.15f, 0.78f, 0.95f), i % 2 == 0 ? cliffUpperMat : cliffMidMat);
                outcrop.transform.localRotation = Quaternion.Euler(22f, i * 36f, 14f);

                // Hanging mossy vine cascade over cliff lip
                if (i % 2 == 0)
                {
                    GameObject vine = new GameObject($"HangingVine_{i}");
                    vine.transform.SetParent(cliffRoot.transform, false);
                    vine.transform.localPosition = rimDir * (rimR + 0.05f);
                    vine.transform.localRotation = Quaternion.LookRotation(rimDir, Vector3.up);
                    for (int seg = 0; seg < 4; seg++)
                    {
                        float vy = -0.18f - seg * 0.42f;
                        float vz = 0.06f + seg * 0.04f;
                        float vs = 0.38f - seg * 0.06f;
                        CreateCustomMesh($"Leaf_{seg}", vine.transform, icoMesh, new Vector3(0f, vy, vz),
                            new Vector3(vs, 0.28f, vs * 0.7f), seg % 2 == 0 ? mossLightMat : vineDarkMat);
                    }
                }
            }

            // 2) 4 Floating Satellite Mini-Islets with glowing root-crystals hovering around the island!
            (Vector3 pos, float scale, float phase)[] islets =
            {
                (new Vector3(-islandRadius - 3.6f, -1.25f,  3.8f), 1.25f, 0.3f),
                (new Vector3( islandRadius + 3.8f, -1.85f,  2.9f), 1.05f, 1.7f),
                (new Vector3(-islandRadius - 2.9f, -2.35f, -4.6f), 1.15f, 3.1f),
                (new Vector3( islandRadius + 3.2f, -0.95f, -3.9f), 0.95f, 4.4f)
            };
            for (int s = 0; s < islets.Length; s++)
            {
                GameObject sat = new GameObject($"FloatingSatelliteIslet_{s + 1}");
                sat.transform.SetParent(cliffRoot.transform, false);
                sat.transform.localPosition = islets[s].pos;
                float sc = islets[s].scale;
                CreateCustomMesh("RockCone", sat.transform, icoMesh, new Vector3(0f, -0.45f * sc, 0f), new Vector3(1.25f * sc, 1.05f * sc, 1.15f * sc), cliffMidMat);
                CreateCylinder("GrassCap",   sat.transform, Vector3.zero, new Vector3(1.32f * sc, 0.12f * sc, 1.22f * sc), mossLightMat, false);
                CreateCustomMesh("UnderCrystal", sat.transform, icoMesh, new Vector3(0f, -1.05f * sc, 0f), new Vector3(0.24f * sc, 0.48f * sc, 0.24f * sc), crystalGlowMat);
                sat.AddComponent<FloatingCloudDrift>().Configure(0.22f, 0.75f, 0.08f, 0.30f, islets[s].phase);
            }
        }

        private static void BuildCrystalSpringPond(
            Transform parent, Vector3 pos, Mesh icoMesh,
            Material stoneLight, Material stoneMid, Material waterCyan, Material reedGreen, Material lilyBloom)
        {
            GameObject pond = new GameObject("Landmark_CrystalSpringPond");
            pond.transform.SetParent(parent, false);
            pond.transform.localPosition = pos;

            CreateCylinder("WaterSurface", pond.transform, new Vector3(0f, 0.035f, 0f), new Vector3(2.45f, 0.025f, 1.95f), waterCyan, false);
            for (int r = 0; r < 12; r++)
            {
                float a = (r / 12f) * Mathf.PI * 2f;
                Vector3 rp = new Vector3(Mathf.Cos(a) * 1.24f, 0.08f, Mathf.Sin(a) * 0.98f);
                CreateCustomMesh($"RimStone_{r}", pond.transform, icoMesh, rp, new Vector3(0.38f, 0.18f, 0.32f), r % 2 == 0 ? stoneLight : stoneMid);
            }
            // Lily pads + lotus flower + reeds
            CreateCylinder("LilyPad_1", pond.transform, new Vector3(-0.38f, 0.055f,  0.22f), new Vector3(0.38f, 0.015f, 0.38f), reedGreen, false);
            CreateCylinder("LilyPad_2", pond.transform, new Vector3( 0.42f, 0.055f, -0.18f), new Vector3(0.32f, 0.015f, 0.32f), reedGreen, false);
            CreateSphere("LotusBloom",  pond.transform, new Vector3(-0.38f, 0.11f,   0.22f), Vector3.one * 0.14f, lilyBloom);
            for (int rd = 0; rd < 3; rd++)
            {
                CreateCylinder($"Reed_{rd}", pond.transform, new Vector3(0.88f + rd * 0.12f, 0.34f, 0.52f - rd * 0.10f), new Vector3(0.04f, 0.32f, 0.04f), reedGreen, false);
            }
            CapsuleCollider col = pond.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.4f, 0f); col.radius = 1.22f; col.height = 1.0f;
        }

        private static void BuildVillageWindTower(Transform parent, Vector3 pos, float yaw, Material woodDark, Material woodLight, Material sailWhite, Material beaconGlow)
        {
            GameObject tw = new GameObject("Landmark_VillageWindTower");
            tw.transform.SetParent(parent, false);
            tw.transform.localPosition = pos;
            tw.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            CreateCylinder("StonePlinth", tw.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.15f, 0.15f, 1.15f), GetMat("StoneMid", "#9B9794", 0.07f), false);
            CreateBox("TowerMast", tw.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.52f, 2.25f, 0.52f), woodLight, false);
            CreateBox("TowerCap",  tw.transform, new Vector3(0f, 2.56f, 0f), new Vector3(0.72f, 0.24f, 0.72f), woodDark, false);
            CreateSphere("Beacon", tw.transform, new Vector3(0f, 2.82f, 0f), Vector3.one * 0.22f, beaconGlow);

            GameObject rotor = new GameObject("WindRotor");
            rotor.transform.SetParent(tw.transform, false);
            rotor.transform.localPosition = new Vector3(0f, 2.22f, 0.34f);
            rotor.AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, 42f));
            for (int b = 0; b < 4; b++)
            {
                GameObject arm = new GameObject($"Blade_{b}");
                arm.transform.SetParent(rotor.transform, false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, b * 90f);
                CreateBox("Spar", arm.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.06f, 1.10f, 0.06f), woodDark, false);
                CreateBox("Sail", arm.transform, new Vector3(0.14f, 0.68f, 0.02f), new Vector3(0.24f, 0.78f, 0.03f), sailWhite, false);
            }

            CapsuleCollider col = tw.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.2f, 0f); col.radius = 0.56f; col.height = 2.4f;
        }

        private static void BuildVillageSignpost(Transform parent, Vector3 pos, float yaw, Material woodDark, Material woodLight)
        {
            GameObject sp = new GameObject("Prop_DirectionalSignpost");
            sp.transform.SetParent(parent, false);
            sp.transform.localPosition = pos;
            sp.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Post",   sp.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.14f, 1.70f, 0.14f), woodDark, false);
            CreateBox("Sign_N", sp.transform, new Vector3(0f, 1.48f, 0.22f), new Vector3(0.10f, 0.20f, 0.68f), woodLight, false, Quaternion.Euler(0f, 12f, 0f));
            CreateBox("Sign_W", sp.transform, new Vector3(-0.24f, 1.22f, 0f), new Vector3(0.68f, 0.20f, 0.10f), woodLight, false, Quaternion.Euler(0f, -8f, 0f));
            CreateBox("Sign_E", sp.transform, new Vector3( 0.24f, 0.96f, 0f), new Vector3(0.68f, 0.20f, 0.10f), woodLight, false, Quaternion.Euler(0f,  6f, 0f));
            CapsuleCollider col = sp.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.85f, 0f); col.radius = 0.20f; col.height = 1.7f;
        }

        private static void BuildCobblestoneTrail(Transform parent, Vector3 from, Vector3 to, int count, Material stoneA, Material stoneB)
        {
            GameObject trail = new GameObject("Cobblestone_Trail");
            trail.transform.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? i / (float)(count - 1) : 0.5f;
                Vector3 p = Vector3.Lerp(from, to, t);
                float sideOffset = (i % 2 == 0 ? 1f : -1f) * 0.14f;
                Vector3 perp = Vector3.Cross((to - from).normalized, Vector3.up) * sideOffset;
                CreateCylinder($"Stone_{i}", trail.transform,
                    new Vector3(p.x + perp.x, 0.032f, p.z + perp.z),
                    new Vector3(0.58f, 0.022f, 0.46f),
                    i % 2 == 0 ? stoneA : stoneB,
                    false,
                    Quaternion.Euler(0f, i * 37f, 0f));
            }
        }

        private static void BuildLanternPost(Transform parent, Vector3 pos, float yaw, Material woodMat, Material metalMat, Material glowMat)
        {
            GameObject post = new GameObject("Prop_LanternPost");
            post.transform.SetParent(parent, false);
            post.transform.localPosition = pos;
            post.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateCylinder("Base", post.transform, new Vector3(0f, 0.10f, 0f), new Vector3(0.38f, 0.10f, 0.38f), metalMat, false);
            CreateBox("Pole",      post.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.16f, 2.15f, 0.16f), woodMat, false);
            CreateBox("Arm",       post.transform, new Vector3(0f, 2.12f, 0.28f), new Vector3(0.12f, 0.12f, 0.68f), woodMat, false);
            CreateBox("LanternCap",post.transform, new Vector3(0f, 1.98f, 0.52f), new Vector3(0.34f, 0.08f, 0.34f), metalMat, false);
            CreateBox("LanternLamp",post.transform,new Vector3(0f, 1.78f, 0.52f), new Vector3(0.26f, 0.32f, 0.26f), glowMat, false);
            CapsuleCollider col = post.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.0f, 0f); col.radius = 0.22f; col.height = 2.0f;
        }

        private static void BuildWoodenFence(Transform parent, Vector3 pos, float yaw, int segments, Material woodMat)
        {
            GameObject fence = new GameObject("Prop_WoodenFence");
            fence.transform.SetParent(parent, false);
            fence.transform.localPosition = pos;
            fence.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float segLen = 1.25f;
            float totalLen = segments * segLen;
            for (int i = 0; i <= segments; i++)
            {
                float x = -totalLen * 0.5f + i * segLen;
                CreateBox($"Post_{i}", fence.transform, new Vector3(x, 0.42f, 0f), new Vector3(0.14f, 0.84f, 0.14f), woodMat, false);
            }
            CreateBox("RailTop", fence.transform, new Vector3(0f, 0.64f, 0f), new Vector3(totalLen + 0.12f, 0.09f, 0.08f), woodMat, false);
            CreateBox("RailBot", fence.transform, new Vector3(0f, 0.32f, 0f), new Vector3(totalLen + 0.12f, 0.09f, 0.08f), woodMat, false);
            BoxCollider col = fence.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f); col.size = new Vector3(totalLen + 0.20f, 0.90f, 0.24f);
        }

        private static void BuildFlowerPlanter(Transform parent, Vector3 pos, float yaw, Material woodMat, Material leafMat, Material bloomA, Material bloomB)
        {
            GameObject planter = new GameObject("Prop_FlowerPlanter");
            planter.transform.SetParent(parent, false);
            planter.transform.localPosition = pos;
            planter.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Trough", planter.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.35f, 0.44f, 0.58f), woodMat, true);
            CreateBox("Hedge",  planter.transform, new Vector3(0f, 0.50f, 0f), new Vector3(1.18f, 0.24f, 0.44f), leafMat, false);
            for (int i = -1; i <= 1; i++)
            {
                CreateSphere($"Flower_{i}", planter.transform, new Vector3(i * 0.36f, 0.66f, 0f), Vector3.one * 0.16f, i % 2 == 0 ? bloomA : bloomB);
            }
        }

        private static void BuildCrateAndBarrelSet(Transform parent, Vector3 pos, float yaw, Material woodLight, Material woodDark, Material metalBand)
        {
            GameObject grp = new GameObject("Prop_CratesAndBarrel");
            grp.transform.SetParent(parent, false);
            grp.transform.localPosition = pos;
            grp.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Crate_Main",  grp.transform, new Vector3(-0.32f, 0.32f, 0f), new Vector3(0.64f, 0.64f, 0.64f), woodLight, false);
            CreateBox("Crate_Small", grp.transform, new Vector3(-0.26f, 0.84f, -0.04f), new Vector3(0.44f, 0.42f, 0.44f), woodDark, false, Quaternion.Euler(0f, 18f, 0f));
            CreateCylinder("Barrel", grp.transform, new Vector3( 0.36f, 0.38f, 0.12f), new Vector3(0.54f, 0.38f, 0.54f), woodDark, false);
            CreateCylinder("Band",   grp.transform, new Vector3( 0.36f, 0.46f, 0.12f), new Vector3(0.56f, 0.05f, 0.56f), metalBand, false);
            BoxCollider col = grp.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0.05f); col.size = new Vector3(1.35f, 0.95f, 0.85f);
        }

        private static void BuildScannableCrystalCluster(
            Transform parent, string name, Vector3 pos, Mesh icoMesh, Material dormantMat, Material activeMat,
            string flagId, string discoveryMsg)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            CreateCylinder("StoneRing", root.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.92f, 0.04f, 0.92f), dormantMat, false);
            CreateCustomMesh("Crystal_Base", root.transform, icoMesh, new Vector3(-0.22f, 0.22f, 0.10f), new Vector3(0.32f, 0.38f, 0.32f), dormantMat);
            GameObject mainGem = CreateCustomMesh("Crystal_Core", root.transform, icoMesh, new Vector3(0.06f, 0.38f, -0.04f), new Vector3(0.38f, 0.60f, 0.38f), dormantMat);
            mainGem.transform.localRotation = Quaternion.Euler(14f, 28f, -10f);
            root.AddComponent<ScannableDataNode>().Configure(
                flagId, "cristal_brisa", 2, 15, discoveryMsg, mainGem.GetComponent<Renderer>(), dormantMat, activeMat);
        }

        private static void PlaceSkyCloudsRing(GameObject[] cloudPrefabs)
        {
            GameObject skyClouds = new GameObject("FloatingClouds_Sky");
            (int idx, Vector3 p, float y, float s, float ph)[] spots =
            {
                (2, new Vector3( 8.6f,  3.2f,  6.8f),  12f, 2.15f, 0.2f),
                (4, new Vector3(-9.6f,  1.8f,  2.4f), -18f, 1.75f, 1.4f),
                (5, new Vector3(-7.6f, -6.2f, -6.2f),  24f, 2.35f, 2.7f),
                (0, new Vector3( 6.8f, -6.4f, -5.8f), -12f, 1.75f, 3.9f),
                (1, new Vector3(-2.5f,  5.5f, 14.5f),  40f, 2.50f, 0.9f),
                (3, new Vector3(14.5f,  0.6f, -1.5f), -35f, 2.20f, 2.1f),
                (2, new Vector3(-15.5f,-1.8f, -1.0f),  65f, 2.30f, 4.5f),
                (1, new Vector3( 6.5f,  4.6f, 15.0f), -25f, 2.10f, 5.1f),
                (0, new Vector3(-11.5f, 4.4f, 11.0f),  30f, 1.95f, 1.8f),
                (4, new Vector3( 0.5f, -6.2f, 11.5f),   8f, 2.00f, 3.2f),
                (5, new Vector3(13.0f, -3.5f,  8.5f), -50f, 2.15f, 0.6f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var c = spots[i];
                PlaceCloud(GetPrefab(cloudPrefabs, c.idx), skyClouds.transform, $"Cloud_Sky_{i + 1:00}", c.p, c.y, c.s, 0.24f, 0.60f + (i % 3) * 0.12f, 0.16f, c.ph);
            }
        }

        private static void BuildPlazaPaths(Transform parent, Material stoneLight, Material stoneMid, Material sandPath)
        {
            GameObject root = new GameObject("Plaza_Paths");
            root.transform.SetParent(parent, false);
            Material sandTrim = GetMat("SandTrim", "#DDA95B", 0.06f);
            CreateCylinder("CentralPlaza_Outer", root.transform, new Vector3(0f, 0.012f, 0.25f), new Vector3(7.65f, 0.022f, 7.65f), sandTrim, false);
            CreateCylinder("CentralPlaza_Trim",  root.transform, new Vector3(0f, 0.018f, 0.25f), new Vector3(7.20f, 0.024f, 7.20f), stoneMid, false);
            CreateCylinder("CentralPlaza_Disk",  root.transform, new Vector3(0f, 0.028f, 0.25f), new Vector3(6.75f, 0.024f, 6.75f), stoneLight, false);
            CreateCylinder("CentralPlaza_Inlay", root.transform, new Vector3(0f, 0.034f, 0.25f), new Vector3(4.65f, 0.020f, 4.65f), stoneMid, false);
            CreateBox("Path_ToObservatory", root.transform, new Vector3(-2.15f, 0.024f, 1.95f), new Vector3(1.65f, 0.024f, 3.65f), stoneLight, false, Quaternion.Euler(0f, -45f, 0f));
            CreateBox("Path_ToWorkshop",    root.transform, new Vector3( 1.35f, 0.024f, 2.55f), new Vector3(1.65f, 0.024f, 3.65f), stoneLight, false, Quaternion.Euler(0f,  28f, 0f));
            CreateBox("Path_ToLab",         root.transform, new Vector3( 3.15f, 0.024f, 0.20f), new Vector3(1.55f, 0.024f, 3.25f), stoneLight, false, Quaternion.Euler(0f,  90f, 0f));
            CreateBox("Path_ToPortal",      root.transform, new Vector3( 3.45f, 0.024f,-3.10f), new Vector3(1.65f, 0.024f, 5.95f), stoneLight, false, Quaternion.Euler(0f, -45f, 0f));
            CreateBox("Path_EntrySand",     root.transform, new Vector3(-2.05f, 0.028f,-4.25f), new Vector3(2.15f, 0.024f, 4.95f), sandPath,   false, Quaternion.Euler(0f,  32f, 0f));
            BuildCobblestoneTrail(root.transform, new Vector3(-1.35f, 0f, -2.95f), new Vector3(-3.35f, 0f, -5.65f), 5, stoneLight, stoneMid);
        }

        private static void BuildAtomFountain(Transform parent, Vector3 pos, Mesh torusMesh, Material stoneLight, Material stoneMid, Material waterCyan, Material silverMat, Material atomRed)
        {
            GameObject root = new GameObject("Landmark_AtomFountain");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            CreateCylinder("Basin_Outer", root.transform, new Vector3(0f, 0.20f, 0f), new Vector3(3.15f, 0.20f, 3.15f), stoneLight, false);
            CreateCylinder("Basin_Water", root.transform, new Vector3(0f, 0.43f, 0f), new Vector3(2.82f, 0.05f, 2.82f), waterCyan, false);
            for (int r = 0; r < 10; r++)
            {
                float ang = r * 36f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                CreateBox($"Basin_Lip_{r}", root.transform, dir * 1.54f + Vector3.up * 0.47f, new Vector3(1.06f, 0.16f, 0.26f), stoneMid, false, Quaternion.Euler(0f, ang, 0f));
            }
            CreateCylinder("Fountain_Pod", root.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.68f, 0.24f, 0.68f), stoneMid, false);
            CreateCylinder("Water_Jet",    root.transform, new Vector3(0f, 1.85f, 0f), new Vector3(0.28f, 1.25f, 0.28f), waterCyan, false);
            CreateSphere("Water_Crest",    root.transform, new Vector3(0f, 3.05f, 0f), new Vector3(0.55f, 0.42f, 0.55f), waterCyan);

            GameObject hub = new GameObject("Atom_Orbits");
            hub.transform.SetParent(root.transform, false);
            hub.transform.localPosition = new Vector3(0f, 1.92f, 0f);
            hub.AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 24f, 0f));
            CreateSphere("Atom_Nucleus", hub.transform, Vector3.zero, Vector3.one * 0.68f, atomRed);
            for (int i = 0; i < 3; i++)
            {
                CreateCustomMesh($"Orbit_{i}", hub.transform, torusMesh, Vector3.zero, Vector3.one * 1.18f, silverMat).transform.localRotation = Quaternion.Euler(52f, i * 120f, 0f);
            }

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.1f, 0f); col.radius = 1.68f; col.height = 2.2f;
            AttachDialogue(root, "FUENTE ATÓMICA CENTRAL", "[A] Consultar Progreso Global", new[]
            {
                "La Fuente Atómica Central refleja el equilibrio de la Red Raíz en todo el Archipiélago Sintético.",
                "Cada terminal restaurada devuelve estabilidad y abre nuevas rutas entre islas."
            }, "plaza_inspected_atom", 3.15f, 3.65f);
        }

        private static void BuildObservatory(Transform parent, Vector3 pos, float yaw, Mesh domeMesh, Material wallCream, Material roofCoral, Material woodDark, Material whiteDome, Material darkMetal, Material silverMetal, Material windowBlue, Material stoneMid)
        {
            GameObject root = new GameObject("Building_Observatory");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            CreateBox("Obs_Base",   root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.90f, 0.24f, 2.70f), stoneMid, false);
            CreateBox("Obs_Body",   root.transform, new Vector3(0f, 0.92f, 0f), new Vector3(2.65f, 1.48f, 2.45f), wallCream, false);
            CreateBox("Obs_Collar", root.transform, new Vector3(0f, 1.76f, 0f), new Vector3(2.96f, 0.30f, 2.76f), roofCoral, false);
            CreateBox("Obs_Door",   root.transform, new Vector3(0f, 0.62f, 1.24f), new Vector3(0.84f, 1.12f, 0.12f), woodDark, false);
            CreateBox("Obs_Win",    root.transform, new Vector3(-1.34f, 0.88f, 0f), new Vector3(0.10f, 0.68f, 0.84f), windowBlue, false);
            CreateCustomMesh("Obs_Dome", root.transform, domeMesh, new Vector3(0f, 1.88f, 0f), Vector3.one, whiteDome);
            CreateBox("Obs_Slit",   root.transform, new Vector3(-0.35f, 2.55f, -0.25f), new Vector3(0.46f, 1.15f, 0.95f), darkMetal, false, Quaternion.Euler(-28f, -62f, 0f));

            GameObject scope = new GameObject("Obs_Telescope");
            scope.transform.SetParent(root.transform, false);
            scope.transform.localPosition = new Vector3(-0.42f, 2.76f, -0.20f);
            scope.transform.localRotation = Quaternion.Euler(-34f, -68f, 0f);
            CreateCylinder("Tube", scope.transform, new Vector3(0f, 0f, 0.55f), new Vector3(0.36f, 0.72f, 0.36f), silverMetal, false, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("Ring", scope.transform, new Vector3(0f, 0f, 1.15f), new Vector3(0.46f, 0.14f, 0.46f), darkMetal, false, Quaternion.Euler(90f, 0f, 0f));

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.2f, 0.08f); col.size = new Vector3(2.96f, 2.4f, 2.88f);
            root.AddComponent<ActOneNpcDialogueInteractable>().Configure(
                ActOneSpeakerRole.PlazaObservatory, "[A] Consultar Observatorio de Datos", 3.10f, 3.75f);
        }

        private static void BuildGearsWorkshop(Transform parent, Vector3 pos, float yaw, Mesh gableRoofMesh, Mesh gearMesh, Material wallWood, Material woodDark, Material roofPurple, Material roofPeach, Material brassGold, Material stoneDark, Material windowBlue)
        {
            GameObject root = new GameObject("Building_GearsWorkshop");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            CreateBox("Shop_Base", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(3.05f, 0.24f, 2.55f), stoneDark, false);
            CreateBox("Shop_Body", root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(2.85f, 1.72f, 2.35f), wallWood, false);
            CreateBox("Shop_Door", root.transform, new Vector3(0f, 0.58f, 1.20f), new Vector3(0.76f, 1.02f, 0.10f), woodDark, false);
            CreateBox("Shop_Win",  root.transform, new Vector3(-1.45f, 0.90f, 0f), new Vector3(0.08f, 0.62f, 0.72f), windowBlue, false);
            CreateCustomMesh("Shop_Roof", root.transform, gableRoofMesh, new Vector3(0f, 1.88f, 0f), Vector3.one, roofPurple);
            for (int s = -1; s <= 1; s += 2)
            {
                CreateBox($"StripeL_{s}", root.transform, new Vector3(-0.78f, 2.58f, s * 0.68f), new Vector3(1.62f, 0.10f, 0.56f), roofPeach, false, Quaternion.Euler(0f, 0f, 40f));
                CreateBox($"StripeR_{s}", root.transform, new Vector3( 0.78f, 2.58f, s * 0.68f), new Vector3(1.62f, 0.10f, 0.56f), roofPeach, false, Quaternion.Euler(0f, 0f, -40f));
            }
            CreateCustomMesh("Gear_1", root.transform, gearMesh, new Vector3(0.02f, 1.82f, 1.26f), Vector3.one * 0.95f, brassGold).AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, 26f));
            CreateCustomMesh("Gear_2", root.transform, gearMesh, new Vector3(-0.74f, 1.50f, 1.26f), Vector3.one * 0.68f, brassGold).AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, -36f));
            CreateCustomMesh("Gear_3", root.transform, gearMesh, new Vector3( 0.72f, 1.42f, 1.26f), Vector3.one * 0.62f, brassGold).AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, -40f));

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.2f, 0f); col.size = new Vector3(3.10f, 2.4f, 2.60f);
            AttachDialogue(root, "TALLER DE INGENIERÍA", "[A] Entrenar y Mejorar Agentes", new[]
            {
                "Aquí podrás entrenar, equipar y evolucionar a tus Agentes de Núcleo a Especialista y Maestro.",
                "Reúne afinidad resolviendo desafíos STEAM junto a Nimbo para desbloquear su siguiente etapa."
            }, "plaza_inspected_workshop", 3.10f, 3.65f);
        }

        private static void BuildLabAndGreenhouse(Transform parent, Vector3 pos, float yaw, Mesh icoMesh, Material labWall, Material labGreen, Material stoneMid, Material whiteFrame, Material potionPink, Material potionGreen, Material glassMat, Material plantMat)
        {
            GameObject root = new GameObject("Building_LabGreenhouse");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            CreateBox("Lab_Base", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.55f, 0.24f, 2.25f), stoneMid, false);
            CreateBox("Lab_Body", root.transform, new Vector3(0f, 0.96f, 0f), new Vector3(2.35f, 1.56f, 2.05f), labWall, false);
            CreateBox("Lab_Roof", root.transform, new Vector3(0f, 1.82f, 0f), new Vector3(2.58f, 0.28f, 2.28f), labGreen, false);
            CreateBox("Lab_Door", root.transform, new Vector3(0f, 0.56f, 1.05f), new Vector3(0.66f, 0.96f, 0.08f), labGreen, false);
            CreateCylinder("FlaskP", root.transform, new Vector3(-0.52f, 2.16f, 0.10f), new Vector3(0.76f, 0.22f, 0.76f), potionPink, false);
            CreateCylinder("NeckP",  root.transform, new Vector3(-0.52f, 2.66f, 0.10f), new Vector3(0.28f, 0.42f, 0.28f), whiteFrame, false);
            CreateCylinder("FlaskG", root.transform, new Vector3( 0.45f, 2.18f,-0.08f), new Vector3(0.84f, 0.24f, 0.84f), potionGreen, false);
            CreateCylinder("NeckG",  root.transform, new Vector3( 0.45f, 2.74f,-0.08f), new Vector3(0.32f, 0.46f, 0.32f), whiteFrame, false);

            BoxCollider labCol = root.AddComponent<BoxCollider>();
            labCol.center = new Vector3(0f, 1.1f, 0f); labCol.size = new Vector3(2.60f, 2.2f, 2.30f);

            GameObject gh = new GameObject("Greenhouse_Conservatory");
            gh.transform.SetParent(root.transform, false);
            gh.transform.localPosition = new Vector3(-2.02f, 0f, 0.15f);
            CreateBox("GH_Base",  gh.transform, new Vector3(0f, 0.16f, 0f), new Vector3(1.88f, 0.32f, 1.65f), stoneMid, false);
            CreateBox("GH_Glass", gh.transform, new Vector3(0f, 0.80f, 0f), new Vector3(1.74f, 0.98f, 1.50f), glassMat, false);
            CreateBox("GH_RoofL", gh.transform, new Vector3(0f, 1.44f,-0.36f), new Vector3(1.78f, 0.08f, 0.92f), glassMat, false, Quaternion.Euler(28f, 0f, 0f));
            CreateBox("GH_RoofR", gh.transform, new Vector3(0f, 1.44f, 0.36f), new Vector3(1.78f, 0.08f, 0.92f), glassMat, false, Quaternion.Euler(-28f, 0f, 0f));
            for (int px = -1; px <= 1; px++) BuildFacetedBush(gh.transform, new Vector3(px * 0.48f, 0.30f, 0f), icoMesh, plantMat, 0.32f, false);
            BoxCollider ghCol = gh.AddComponent<BoxCollider>();
            ghCol.center = new Vector3(0f, 0.85f, 0f); ghCol.size = new Vector3(1.92f, 1.70f, 1.70f);

            AttachDialogue(root, "LABORATORIO-INVERNADERO", "[A] Organizar Datos y Recursos", new[]
            {
                "El Laboratorio-Invernadero clasifica muestras biológicas y cristales de datos de cada región.",
                "Recuerda: un buen conjunto de datos necesita diversidad de todas las islas para evitar sesgos como el de NEXO."
            }, "plaza_inspected_lab", 3.30f, 3.55f);
        }

        private static void BuildArmillarySphere(Transform parent, Vector3 pos, Mesh torusMesh, Material stoneMat, Material brassGold)
        {
            GameObject root = new GameObject("Exhibit_ArmillarySphere");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            CreateCylinder("Pedestal", root.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.82f, 0.14f, 0.82f), stoneMat, false);
            CreateCylinder("Stem",     root.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.22f, 0.26f, 0.22f), brassGold, false);
            GameObject rings = new GameObject("Rings");
            rings.transform.SetParent(root.transform, false);
            rings.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            rings.AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 18f, 0f));
            CreateCustomMesh("R1", rings.transform, torusMesh, Vector3.zero, Vector3.one * 0.56f, brassGold).transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            CreateCustomMesh("R2", rings.transform, torusMesh, Vector3.zero, Vector3.one * 0.48f, brassGold).transform.localRotation = Quaternion.Euler(80f, 45f, 0f);
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f); col.radius = 0.58f; col.height = 1.8f;
            AttachDialogue(root, "ESFERA ARMILAR", "[A] Girar Esfera Armilar", new[] { "Instrumento de navegación celeste usado para calibrar las rutas entre islas flotantes." }, "plaza_inspected_armillary", 2.15f, 2.15f);
        }

        private static void BuildNewtonsCradle(Transform parent, Vector3 pos, float yaw, Material woodMat, Material silverMat, Material darkMetal)
        {
            GameObject root = new GameObject("Exhibit_NewtonsCradle");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Base", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.15f, 0.24f, 0.88f), woodMat, false);
            for (int z = -1; z <= 1; z += 2)
            {
                CreateCylinder($"PL_{z}", root.transform, new Vector3(-0.92f, 0.96f, z * 0.34f), new Vector3(0.09f, 0.82f, 0.09f), silverMat, false);
                CreateCylinder($"PR_{z}", root.transform, new Vector3( 0.92f, 0.96f, z * 0.34f), new Vector3(0.09f, 0.82f, 0.09f), silverMat, false);
                CreateCylinder($"Top_{z}",root.transform, new Vector3( 0.00f, 1.76f, z * 0.34f), new Vector3(0.09f, 0.96f, 0.09f), silverMat, false, Quaternion.Euler(0f, 0f, 90f));
            }
            for (int i = 0; i < 5; i++)
            {
                GameObject p = new GameObject($"P_{i}");
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = new Vector3((i - 2) * 0.32f, 1.74f, 0f);
                p.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -22f : 0f);
                CreateCylinder("Str", p.transform, new Vector3(0f, -0.52f, 0f), new Vector3(0.03f, 0.56f, 0.03f), darkMetal, false);
                CreateSphere("Ball",  p.transform, new Vector3(0f, -1.06f, 0f), Vector3.one * 0.31f, silverMat);
            }
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.92f, 0f); col.size = new Vector3(2.20f, 1.85f, 0.94f);
            AttachDialogue(root, "PÉNDULO DE NEWTON", "[A] Probar Péndulo de Newton", new[] { "¡Clac! Conservación de momento y energía — la especialidad del Agente Vector." }, "plaza_inspected_cradle", 2.50f, 2.35f);
        }

        private static void BuildHologramKiosk(Transform parent, Vector3 pos, float yaw, Material stoneMid, Material stoneDark, Material cyanGlow, Material holoBlue, Material greenMat)
        {
            GameObject root = new GameObject("Exhibit_HologramMapKiosk");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Ped",  root.transform, new Vector3(0f, 0.36f, 0f), new Vector3(1.18f, 0.72f, 0.68f), stoneDark, false);
            CreateBox("Desk", root.transform, new Vector3(0f, 0.74f, 0.08f), new Vector3(1.36f, 0.14f, 0.82f), stoneMid, false, Quaternion.Euler(14f, 0f, 0f));
            CreateBox("Keys", root.transform, new Vector3(0f, 0.82f, 0.12f), new Vector3(0.92f, 0.05f, 0.42f), cyanGlow, false, Quaternion.Euler(14f, 0f, 0f));
            GameObject holo = new GameObject("Holo");
            holo.transform.SetParent(root.transform, false);
            holo.transform.localPosition = new Vector3(0f, 1.56f, -0.10f);
            holo.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            CreateBox("Panel", holo.transform, Vector3.zero, new Vector3(2.05f, 1.12f, 0.04f), holoBlue, false);
            CreateBox("MapA",  holo.transform, new Vector3(-0.45f, 0.12f, 0.03f), new Vector3(0.62f, 0.36f, 0.03f), greenMat, false);
            CreateBox("MapB",  holo.transform, new Vector3( 0.38f,-0.08f, 0.03f), new Vector3(0.72f, 0.40f, 0.03f), greenMat, false);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.95f, 0f); col.size = new Vector3(1.50f, 1.90f, 0.90f);
            AttachDialogue(root, "MAPA HOLOGRÁFICO", "[A] Consultar Mapa del Archipiélago", new[]
            {
                "Ubicación: PLAZA DE LA CIENCIA. Pulsa [X] para ver tus Agentes o [Menú] para guardar.",
                "Cruza el Portal azul del sureste con [A] para visitar Aldea Brisa y encontrar a Nimbo."
            }, "plaza_inspected_map", 2.45f, 2.65f);
        }

        private static void BuildPortalAndBridge(
            Transform parent, Vector3 pos, float yaw,
            Material stoneLight, Material stoneDark, Material portalGlow, Material woodDark, Material woodLight,
            string portalLabel, string targetSceneName, string targetScenePath,
            string targetSpawnId = "default", string gateFlagId = null)
        {
            GameObject root = new GameObject("Landmark_PortalAndBridge");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Mesh icoMesh = GetOrCreateFlatIcosahedronMesh();
            Mesh torusMesh = GetOrCreateFlatTorusMesh("Mesh_FlatTorus_Orbit", 1.0f, 0.055f, 24, 6);
            Mesh discMesh = GetOrCreatePortalDiscMesh("Mesh_PortalDisc", 28);

            Material stoneMid   = GetMat("StoneMid",   "#9B9794", 0.07f);
            Material darkMetal  = GetMat("DarkMetal",  "#4A545E", 0.28f, 0.30f);
            Material brassGold  = GetMat("BrassGold",  "#D9A648", 0.32f, 0.28f);
            Material lanternMat = GetMat("LanternGlow","#FFBE48", 0.20f, 0f, "#E08A1E");
            Material vortexActive  = CreateOrUpdatePortalVortexMaterial("Mat_PortalVortex_Active", active: true);
            Material vortexDormant = CreateOrUpdatePortalVortexMaterial("Mat_PortalVortex_Dormant", active: false);

            bool startsUnlocked = string.IsNullOrWhiteSpace(gateFlagId);
            var activeOnlyVisuals = new List<GameObject>();

            // 1) 3-Tier Stepped Stone Pedestal + Glowing Inlaid Circuit Runes
            CreateBox("Plinth_Tier1", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(3.45f, 0.16f, 1.55f), stoneDark, false);
            CreateBox("Plinth_Tier2", root.transform, new Vector3(0f, 0.20f, 0f), new Vector3(2.95f, 0.14f, 1.22f), stoneMid, false);
            CreateBox("Plinth_Tier3", root.transform, new Vector3(0f, 0.30f, 0f), new Vector3(2.50f, 0.10f, 0.92f), stoneLight, false);

            GameObject runeGroup = new GameObject("Portal_ActiveRunes");
            runeGroup.transform.SetParent(root.transform, false);
            CreateBox("Rune_StepCenter", runeGroup.transform, new Vector3(0f, 0.275f, -0.48f), new Vector3(0.85f, 0.02f, 0.12f), portalGlow, false);
            CreateBox("Rune_StepL",      runeGroup.transform, new Vector3(-0.75f, 0.155f, -0.64f), new Vector3(0.42f, 0.02f, 0.10f), portalGlow, false);
            CreateBox("Rune_StepR",      runeGroup.transform, new Vector3( 0.75f, 0.155f, -0.64f), new Vector3(0.42f, 0.02f, 0.10f), portalGlow, false);
            activeOnlyVisuals.Add(runeGroup);

            // 2) Twin Sculpted Columns with Tech Containment Rings & Capitals
            float archRadius = 1.08f;
            float archSpringY = 1.68f;
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * archRadius;
                CreateBox($"ColBase_{side}",    root.transform, new Vector3(sx, 0.46f, 0f), new Vector3(0.62f, 0.24f, 0.76f), stoneDark, false);
                CreateBox($"ColShaft_{side}",   root.transform, new Vector3(sx, 1.08f, 0f), new Vector3(0.46f, 1.08f, 0.58f), stoneLight, false);
                CreateBox($"ColChamfer_{side}", root.transform, new Vector3(sx, 1.08f, 0f), new Vector3(0.52f, 0.98f, 0.48f), stoneMid, false);
                CreateBox($"TechClamp1_{side}", root.transform, new Vector3(sx, 0.78f, 0f), new Vector3(0.56f, 0.10f, 0.64f), darkMetal, false);
                CreateBox($"TechClamp2_{side}", root.transform, new Vector3(sx, 1.36f, 0f), new Vector3(0.56f, 0.10f, 0.64f), brassGold, false);
                CreateBox($"ColCapital_{side}", root.transform, new Vector3(sx, 1.64f, 0f), new Vector3(0.60f, 0.18f, 0.72f), stoneDark, false);

                // Flanking Conduit Pylons with Levitating Spinning Crystals
                float px = side * 1.82f;
                GameObject pylon = new GameObject($"ConduitPylon_{side}");
                pylon.transform.SetParent(root.transform, false);
                pylon.transform.localPosition = new Vector3(px, 0f, -0.18f);
                CreateCylinder("Base",  pylon.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.54f, 0.18f, 0.54f), stoneDark, false);
                CreateBox("Obelisk",    pylon.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.34f, 0.72f, 0.34f), stoneMid, false);
                CreateCylinder("Collar",pylon.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.42f, 0.06f, 0.42f), brassGold, false);
                GameObject shard = CreateCustomMesh("CrystalShard", pylon.transform, icoMesh, new Vector3(0f, 1.46f, 0f), new Vector3(0.24f, 0.42f, 0.24f), portalGlow);
                shard.AddComponent<AmbientSpinner>().Configure(new Vector3(0f, side * 52f, 0f));
                activeOnlyVisuals.Add(shard);
            }

            // 3) True 9-Segment Curved Voussoir Stone Arch + Keystone
            int voussoirs = 9;
            for (int v = 0; v < voussoirs; v++)
            {
                float t = (v + 0.5f) / voussoirs; // 0..1 across 180 deg semicircle
                float angRad = t * Mathf.PI;
                float vx = -Mathf.Cos(angRad) * archRadius;
                float vy = archSpringY + Mathf.Sin(angRad) * archRadius;
                float rotZ = (t - 0.5f) * -180f;
                bool isKeystone = v == voussoirs / 2;
                Vector3 blockScale = isKeystone ? new Vector3(0.46f, 0.52f, 0.74f) : new Vector3(0.42f, 0.36f, 0.60f);
                Material blockMat = isKeystone ? stoneDark : (v % 2 == 0 ? stoneLight : stoneMid);
                CreateBox($"Voussoir_{v}", root.transform, new Vector3(vx, vy, 0f), blockScale, blockMat, false, Quaternion.Euler(0f, 0f, rotZ));

                if (isKeystone)
                {
                    GameObject crownGem = CreateCustomMesh("Keystone_Core", root.transform, icoMesh, new Vector3(0f, vy + 0.04f, -0.36f), new Vector3(0.22f, 0.28f, 0.16f), portalGlow);
                    GameObject crownGemB = CreateCustomMesh("Keystone_CoreBack", root.transform, icoMesh, new Vector3(0f, vy + 0.04f, 0.36f), new Vector3(0.22f, 0.28f, 0.16f), portalGlow);
                    activeOnlyVisuals.Add(crownGem);
                    activeOnlyVisuals.Add(crownGemB);
                }
            }

            // 4) Dimensional Stereo-Parallax Vortex Horizon + Counter-Rotating Gyro Rings
            Vector3 horizonCenter = new Vector3(0f, 1.52f, 0f);
            Material initialVortexMat = startsUnlocked ? vortexActive : vortexDormant;
            GameObject energyDisc = CreateCustomMesh("Portal_EnergyVortex", root.transform, discMesh, horizonCenter, new Vector3(1.02f, 1.24f, 1f), initialVortexMat);

            // Outer stationary brass bezel inside the stonework
            GameObject outerBezel = CreateCustomMesh("Portal_BrassBezel", root.transform, torusMesh, horizonCenter, new Vector3(1.02f, 1.22f, 1.0f), brassGold);
            outerBezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Inner animated gyro ring (spins around portal axis when unlocked)
            GameObject gyroContainer = new GameObject("Portal_GyroRings");
            gyroContainer.transform.SetParent(root.transform, false);
            gyroContainer.transform.localPosition = horizonCenter;
            gyroContainer.AddComponent<AmbientSpinner>().Configure(new Vector3(0f, 0f, 28f));
            GameObject gyroTorus = CreateCustomMesh("Gyro_CyanRing", gyroContainer.transform, torusMesh, Vector3.zero, new Vector3(0.92f, 1.10f, 0.92f), portalGlow);
            gyroTorus.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            activeOnlyVisuals.Add(gyroContainer);

            for (int i = 0; i < activeOnlyVisuals.Count; i++)
            {
                activeOnlyVisuals[i].SetActive(startsUnlocked);
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.45f, 0f);
            col.size = new Vector3(2.90f, 2.90f, 1.05f);
            root.AddComponent<PortalInteractable>().Configure(
                portalLabel, targetSceneName, targetScenePath, targetSpawnId, 3.10f, 3.15f,
                gateFlagId: gateFlagId,
                energyRenderer: energyDisc.GetComponent<Renderer>(),
                activeMat: vortexActive,
                inactiveMat: vortexDormant,
                unlockedObjects: activeOnlyVisuals.ToArray());

            // 5) Detailed Catenary Suspension Bridge with Twin Towers, Under-Beams, Rope Hangers & Lanterns
            GameObject bridge = new GameObject("Suspension_Bridge");
            bridge.transform.SetParent(root.transform, false);

            for (int side = -1; side <= 1; side += 2)
            {
                float bx = side * 0.96f;
                // Bridgehead timber tower + warm lantern
                CreateBox($"BridgePost_{side}", bridge.transform, new Vector3(bx, 0.72f, 0.68f), new Vector3(0.20f, 1.44f, 0.20f), woodDark, false);
                CreateBox($"PostCap_{side}",    bridge.transform, new Vector3(bx, 1.46f, 0.68f), new Vector3(0.28f, 0.08f, 0.28f), brassGold, false);
                CreateBox($"BridgeLamp_{side}", bridge.transform, new Vector3(bx, 1.24f, 0.48f), new Vector3(0.18f, 0.24f, 0.18f), lanternMat, false);
                // Far cloud-anchor posts
                CreateBox($"FarPost_{side}",    bridge.transform, new Vector3(bx, -0.25f, 6.15f), new Vector3(0.18f, 1.25f, 0.18f), woodDark, false);
            }

            int planks = 13;
            Vector3 prevCableL = Vector3.zero, prevCableR = Vector3.zero;
            for (int i = 0; i < planks; i++)
            {
                float t = i / (float)(planks - 1);
                float z = 0.68f + i * 0.46f;
                float sag = Mathf.Sin(t * Mathf.PI) * 0.36f;
                float deckY = 0.16f - sag - t * 0.68f;
                if (i < 2) deckY = Mathf.Max(0.12f, deckY);

                CreateBox($"Plank_{i}", bridge.transform, new Vector3(0f, deckY, z), new Vector3(1.78f, 0.09f, 0.36f), i % 2 == 0 ? woodLight : woodDark, false);
                // Longitudinal support stringers under planks
                if (i < planks - 1)
                {
                    CreateBox($"StringerL_{i}", bridge.transform, new Vector3(-0.68f, deckY - 0.07f, z + 0.23f), new Vector3(0.12f, 0.08f, 0.50f), woodDark, false);
                    CreateBox($"StringerR_{i}", bridge.transform, new Vector3( 0.68f, deckY - 0.07f, z + 0.23f), new Vector3(0.12f, 0.08f, 0.50f), woodDark, false);
                }

                // Catenary cable curve & vertical rope hangers
                float cableY = Mathf.Lerp(1.36f, 0.32f, t) - Mathf.Sin(t * Mathf.PI) * 0.42f;
                Vector3 curL = new Vector3(-0.96f, cableY, z);
                Vector3 curR = new Vector3( 0.96f, cableY, z);
                if (i > 0)
                {
                    BuildRopeSegment(bridge.transform, $"CableL_{i}", prevCableL, curL, 0.055f, woodLight);
                    BuildRopeSegment(bridge.transform, $"CableR_{i}", prevCableR, curR, 0.055f, woodLight);
                }
                if (i % 2 == 1 && cableY > deckY + 0.12f)
                {
                    float hH = cableY - deckY;
                    CreateBox($"HangerL_{i}", bridge.transform, new Vector3(-0.92f, deckY + hH * 0.5f, z), new Vector3(0.035f, hH, 0.035f), darkMetal, false);
                    CreateBox($"HangerR_{i}", bridge.transform, new Vector3( 0.92f, deckY + hH * 0.5f, z), new Vector3(0.035f, hH, 0.035f), darkMetal, false);
                }
                prevCableL = curL;
                prevCableR = curR;
            }
        }

        private static void BuildRopeSegment(Transform parent, string name, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 delta = b - a;
            float len = delta.magnitude;
            if (len < 0.001f) return;
            CreateBox(name, parent, mid, new Vector3(thickness, thickness, len + 0.03f), mat, false, Quaternion.LookRotation(delta / len, Vector3.up));
        }

        private static Material CreateOrUpdatePortalVortexMaterial(string matName, bool active)
        {
            if (_matCache.TryGetValue(matName, out Material cached) && cached != null) return cached;
            string path = $"{MatsFolder}/{matName}.mat";
            Shader sh = Shader.Find("Perceptron/PortalVortex") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;

            if (active)
            {
                if (m.HasProperty("_CoreColor"))   m.SetColor("_CoreColor", new Color(0.86f, 1.00f, 1.00f, 1f));
                if (m.HasProperty("_MidColor"))    m.SetColor("_MidColor",  new Color(0.14f, 0.80f, 0.98f, 1f));
                if (m.HasProperty("_DeepColor"))   m.SetColor("_DeepColor", new Color(0.03f, 0.16f, 0.34f, 1f));
                if (m.HasProperty("_RimColor"))    m.SetColor("_RimColor",  new Color(0.55f, 0.97f, 1.00f, 1f));
                if (m.HasProperty("_SwirlSpeed"))  m.SetFloat("_SwirlSpeed", 1.65f);
                if (m.HasProperty("_SpiralTight")) m.SetFloat("_SpiralTight", 6.0f);
                if (m.HasProperty("_Parallax"))    m.SetFloat("_Parallax", 0.24f);
                if (m.HasProperty("_Intensity"))   m.SetFloat("_Intensity", 1.32f);
                if (m.HasProperty("_Opacity"))     m.SetFloat("_Opacity", 0.95f);
            }
            else
            {
                if (m.HasProperty("_CoreColor"))   m.SetColor("_CoreColor", new Color(0.45f, 0.36f, 0.28f, 1f));
                if (m.HasProperty("_MidColor"))    m.SetColor("_MidColor",  new Color(0.16f, 0.20f, 0.28f, 1f));
                if (m.HasProperty("_DeepColor"))   m.SetColor("_DeepColor", new Color(0.05f, 0.07f, 0.11f, 1f));
                if (m.HasProperty("_RimColor"))    m.SetColor("_RimColor",  new Color(0.32f, 0.38f, 0.46f, 1f));
                if (m.HasProperty("_SwirlSpeed"))  m.SetFloat("_SwirlSpeed", 0.25f);
                if (m.HasProperty("_SpiralTight")) m.SetFloat("_SpiralTight", 3.5f);
                if (m.HasProperty("_Parallax"))    m.SetFloat("_Parallax", 0.10f);
                if (m.HasProperty("_Intensity"))   m.SetFloat("_Intensity", 0.72f);
                if (m.HasProperty("_Opacity"))     m.SetFloat("_Opacity", 0.82f);
            }

            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            _matCache[matName] = m;
            return m;
        }

        private static Mesh GetOrCreatePortalDiscMesh(string name, int segments)
        {
            string path = $"{MeshesFolder}/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            var verts = new List<Vector3>(segments + 1) { Vector3.zero };
            var uvs = new List<Vector2>(segments + 1) { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>(segments * 3);

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float x = Mathf.Cos(a);
                float y = Mathf.Sin(a);
                verts.Add(new Vector3(x, y, 0f));
                uvs.Add(new Vector2(x * 0.5f + 0.5f, y * 0.5f + 0.5f));
            }

            for (int i = 0; i < segments; i++)
            {
                int cur = 1 + i;
                int nxt = 1 + ((i + 1) % segments);
                tris.Add(0);
                tris.Add(nxt);
                tris.Add(cur);
            }

            Mesh m = new Mesh { name = name, vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void BuildParkBench(Transform parent, Vector3 pos, float yaw, Material woodMat, Material metalMat)
        {
            GameObject root = new GameObject("Prop_ParkBench");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Seat", root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(1.38f, 0.10f, 0.46f), woodMat, false);
            CreateBox("Back", root.transform, new Vector3(0f, 0.72f,-0.20f), new Vector3(1.38f, 0.44f, 0.10f), woodMat, false, Quaternion.Euler(-12f, 0f, 0f));
            CreateBox("LegL", root.transform, new Vector3(-0.56f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.42f), metalMat, false);
            CreateBox("LegR", root.transform, new Vector3( 0.56f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.42f), metalMat, false);
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, -0.04f); col.size = new Vector3(1.42f, 0.96f, 0.56f);
        }

        private static void BuildFacetedBush(Transform parent, Vector3 pos, Mesh ico, Material mat, float scale, bool addCollider)
        {
            GameObject go = CreateCustomMesh("Bush_LowPoly", parent, ico, pos + Vector3.up * (scale * 0.55f), new Vector3(scale, scale * 0.78f, scale), mat);
            go.transform.localRotation = Quaternion.Euler(10f, pos.x * 47f, 8f);
            if (addCollider) { CapsuleCollider c = go.AddComponent<CapsuleCollider>(); c.radius = 0.85f; c.height = 1.6f; }
        }

        private static void BuildFacetedRock(Transform parent, Vector3 pos, float scale, Mesh ico, Material mat)
        {
            GameObject go = CreateCustomMesh("Rock_LowPoly", parent, ico, pos + Vector3.up * (scale * 0.30f), new Vector3(scale * 1.15f, scale * 0.65f, scale * 0.92f), mat);
            go.transform.localRotation = Quaternion.Euler(12f, 34f, 8f);
            CapsuleCollider c = go.AddComponent<CapsuleCollider>(); c.radius = 0.95f; c.height = 1.8f;
        }

        private static void AttachDialogue(GameObject target, string title, string prompt, string[] pages, string flag, float radius, float promptH)
        {
            target.AddComponent<DialogueInteractable>().Configure(title, prompt, pages, flag, null, null, radius, promptH);
        }

        // =========================================================================
        // MESH & MATERIAL HELPERS
        // =========================================================================

        private static (Mesh grass, Mesh upper, Mesh mid, Mesh deep, Vector2[] walkablePoly) GetOrCreateFloatingIslandMeshes(string prefix, float baseRadius, float apexDepth)
        {
            const int sides = 12;
            Vector2[] topRing = new Vector2[sides];
            Vector2[] walkRing = new Vector2[sides];
            Vector2[] lipRing = new Vector2[sides];
            Vector3[] r1 = new Vector3[sides], r2 = new Vector3[sides], r3 = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                float rJitter = Mathf.Sin(i * 2.3f + 0.7f) * 0.38f + Mathf.Cos(i * 3.7f) * 0.22f;
                float topR = baseRadius + rJitter;
                topRing[i] = new Vector2(Mathf.Cos(a) * topR, Mathf.Sin(a) * topR);
                walkRing[i] = new Vector2(Mathf.Cos(a) * (topR - 0.58f), Mathf.Sin(a) * (topR - 0.58f));
                lipRing[i] = new Vector2(Mathf.Cos(a) * (topR + 0.14f), Mathf.Sin(a) * (topR + 0.14f));

                float a1 = a + (Mathf.PI / sides);
                r1[i] = new Vector3(Mathf.Cos(a1) * (topR * 0.94f + Mathf.Sin(i * 4.1f) * 0.55f), -apexDepth * 0.27f + Mathf.Cos(i * 3.1f) * 0.55f, Mathf.Sin(a1) * (topR * 0.94f + Mathf.Sin(i * 4.1f) * 0.55f));
                r2[i] = new Vector3(Mathf.Cos(a)  * (topR * 0.68f + Mathf.Cos(i * 2.9f + 1.2f) * 0.70f), -apexDepth * 0.55f + Mathf.Sin(i * 3.7f) * 0.70f, Mathf.Sin(a)  * (topR * 0.68f + Mathf.Cos(i * 2.9f + 1.2f) * 0.70f));
                r3[i] = new Vector3(Mathf.Cos(a1) * (topR * 0.32f + Mathf.Sin(i * 5.3f) * 0.40f), -apexDepth * 0.81f + Mathf.Cos(i * 2.7f) * 0.60f, Mathf.Sin(a1) * (topR * 0.32f + Mathf.Sin(i * 5.3f) * 0.40f));
            }
            Vector3 apex = new Vector3(0.25f, -apexDepth, -0.35f);

            var gV = new List<Vector3>(); var gT = new List<int>();
            var uV = new List<Vector3>(); var uT = new List<int>();
            var mV = new List<Vector3>(); var mT = new List<int>();
            var dV = new List<Vector3>(); var dT = new List<int>();

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 a = new Vector3(topRing[i].x, 0f, topRing[i].y);
                Vector3 b = new Vector3(topRing[next].x, 0f, topRing[next].y);
                Vector3 al = new Vector3(lipRing[i].x, -0.42f, lipRing[i].y);
                Vector3 bl = new Vector3(lipRing[next].x, -0.42f, lipRing[next].y);

                AddFlatTri(gV, gT, Vector3.zero, a, b, Vector3.up);
                AddFlatQuad(gV, gT, a, b, bl, al, ((a + b) * 0.5f).normalized);

                AddFlatTri(uV, uT, al, bl, r1[i], (al + bl + r1[i]).normalized);
                AddFlatTri(uV, uT, bl, r1[next], r1[i], (bl + r1[next] + r1[i]).normalized);

                AddFlatTri(mV, mT, r1[i], r1[next], r2[next], (r1[i] + r1[next] + Vector3.down * 2f).normalized);
                AddFlatTri(mV, mT, r1[next], r2[(next + 1) % sides], r2[next], (r1[next] + Vector3.down * 2f).normalized);

                AddFlatTri(dV, dT, r2[i], r2[next], r3[i], (r2[i] + r2[next] + Vector3.down * 3f).normalized);
                AddFlatTri(dV, dT, r2[next], r3[next], r3[i], (r2[next] + r3[next] + Vector3.down * 3f).normalized);
                AddFlatTri(dV, dT, r3[i], r3[next], apex, (r3[i] + r3[next] + Vector3.down * 5f).normalized);
            }

            return (
                SaveFlatMesh($"Mesh_{prefix}_GrassTop", gV, gT),
                SaveFlatMesh($"Mesh_{prefix}_CliffUpper", uV, uT),
                SaveFlatMesh($"Mesh_{prefix}_CliffMid", mV, mT),
                SaveFlatMesh($"Mesh_{prefix}_CliffDeep", dV, dT),
                walkRing
            );
        }

        private static Material CreateOrUpdateSkyGradientMaterial()
        {
            Shader s = Shader.Find("EmeraldVR/CozyDiorama_SkyGradient");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
            if (m == null) { m = new Material(s != null ? s : Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(m, SkyMatPath); }
            else if (s != null) m.shader = s;
            if (m.HasProperty("_TopColor")) m.SetColor("_TopColor", HexColor("#197487"));
            if (m.HasProperty("_MidColor")) m.SetColor("_MidColor", HexColor("#2491A2"));
            if (m.HasProperty("_BottomColor")) m.SetColor("_BottomColor", HexColor("#3AAEB9"));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void ConfigureFloatingIslandLighting(Material skyMat)
        {
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = HexColor("#A8E6F0");
            RenderSettings.ambientEquatorColor = HexColor("#7BB8A2");
            RenderSettings.ambientGroundColor = HexColor("#3F6875");
            RenderSettings.fog = false;

            GameObject sunGo = new GameObject("DirectionalLight_Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = HexColor("#FFF5DD");
            sun.intensity = 1.38f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.50f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
        }

        private static Bounds NormalizeAndAssignMaterial(GameObject inst, Material mat, float targetHeight)
        {
            Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (mat != null) r.sharedMaterial = mat;
                if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                else combined.Encapsulate(r.bounds);
            }
            if (hasBounds && combined.size.y > 0.001f)
            {
                float s = targetHeight / combined.size.y;
                inst.transform.localScale = Vector3.one * s;
                inst.transform.localPosition = new Vector3(0f, -combined.min.y * s, 0f);
            }
            return combined;
        }

        private static void ConfigurePaletteTexture(string path)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }

        private static Material CreateOrUpdateTexturedMat(string name, Texture2D tex, int maxSize, bool compressedMipmaps, float smoothness)
        {
            if (tex != null && compressedMipmaps)
            {
                TextureImporter ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
                if (ti != null)
                {
                    ti.maxTextureSize = maxSize;
                    ti.textureCompression = TextureImporterCompression.Compressed;
                    ti.mipmapEnabled = true;
                    ti.SaveAndReimport();
                }
            }
            string path = $"{MatsFolder}/{name}.mat";
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(urp); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = urp;
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D FindFirstAlbedoTexture(string folder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static GameObject GetPrefab(GameObject[] arr, int idx) => (arr != null && idx >= 0 && idx < arr.Length) ? arr[idx] : null;

        private static void PlacePrefab(GameObject prefab, Transform parent, string name, Vector3 pos, float yaw, float scale)
        {
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name; go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
        }

        private static void PlaceCloud(GameObject prefab, Transform parent, string name, Vector3 pos, float yaw, float scale, float vA, float vS, float hA, float ph)
        {
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name; go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
            go.AddComponent<FloatingCloudDrift>().Configure(vA, vS, hA, 0.25f, ph);
        }

        private static Material GetMat(string name, string hex, float smoothness, float metallic = 0f, string emissiveHex = null)
        {
            if (_matCache.TryGetValue(name, out Material c) && c != null) return c;
            string path = $"{MatsFolder}/Mat_{name}.mat";
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(urp); AssetDatabase.CreateAsset(m, path); }
            else m.shader = urp;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", HexColor(hex));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            if (!string.IsNullOrEmpty(emissiveHex) && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", HexColor(emissiveHex) * 1.25f); }
            EditorUtility.SetDirty(m);
            _matCache[name] = m;
            return m;
        }

        private static Material GetTransparentMat(string name, Color col, string emissiveHex = null)
        {
            if (_matCache.TryGetValue(name, out Material c) && c != null) return c;
            string path = $"{MatsFolder}/Mat_{name}.mat";
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(urp); AssetDatabase.CreateAsset(m, path); }
            else m.shader = urp;
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.enableInstancing = true;
            if (!string.IsNullOrEmpty(emissiveHex) && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", HexColor(emissiveHex) * 0.9f); }
            EditorUtility.SetDirty(m);
            _matCache[name] = m;
            return m;
        }

        private static Color HexColor(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;

        private static GameObject CreateBox(string name, Transform p, Vector3 pos, Vector3 scale, Material mat, bool keepCol, Quaternion? rot = null)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCol) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject CreateCylinder(string name, Transform p, Vector3 pos, Vector3 scale, Material mat, bool keepCol, Quaternion? rot = null)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCol) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject CreateSphere(string name, Transform p, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = name; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject CreateCustomMesh(string name, Transform p, Mesh mesh, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        private static Mesh GetOrCreateFlatTorusMesh(string name, float R, float r, int mSeg, int nSeg)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < mSeg; i++)
            {
                float u0 = i / (float)mSeg * Mathf.PI * 2f, u1 = (i + 1) / (float)mSeg * Mathf.PI * 2f;
                for (int j = 0; j < nSeg; j++)
                {
                    float v0 = j / (float)nSeg * Mathf.PI * 2f, v1 = (j + 1) / (float)nSeg * Mathf.PI * 2f;
                    Vector3 p00 = TorusPt(R, r, u0, v0), p10 = TorusPt(R, r, u1, v0), p11 = TorusPt(R, r, u1, v1), p01 = TorusPt(R, r, u0, v1);
                    Vector3 cu = new Vector3(Mathf.Cos((u0 + u1) * 0.5f) * R, 0f, Mathf.Sin((u0 + u1) * 0.5f) * R);
                    AddFlatQuad(v, t, p00, p10, p11, p01, (((p00 + p10 + p11 + p01) * 0.25f) - cu).normalized);
                }
            }
            return SaveFlatMesh(name, v, t);
        }
        private static Vector3 TorusPt(float R, float r, float u, float v) => new Vector3((R + r * Mathf.Cos(v)) * Mathf.Cos(u), r * Mathf.Sin(v), (R + r * Mathf.Cos(v)) * Mathf.Sin(u));

        private static Mesh GetOrCreateFlatGearMesh(string name, float oR, float iR, float hR, float th, int teeth)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int steps = teeth * 4; float hz = th * 0.5f;
            Vector2[] rO = new Vector2[steps], rI = new Vector2[steps];
            for (int i = 0; i < steps; i++)
            {
                float a = i / (float)steps * Mathf.PI * 2f;
                float r = (i % 4 == 0 || i % 4 == 1) ? oR : iR;
                rO[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                rI[i] = new Vector2(Mathf.Cos(a) * hR, Mathf.Sin(a) * hR);
            }
            for (int i = 0; i < steps; i++)
            {
                int nx = (i + 1) % steps;
                Vector3 of0 = new(rO[i].x, rO[i].y, hz), of1 = new(rO[nx].x, rO[nx].y, hz), if0 = new(rI[i].x, rI[i].y, hz), if1 = new(rI[nx].x, rI[nx].y, hz);
                Vector3 ob0 = new(rO[i].x, rO[i].y,-hz), ob1 = new(rO[nx].x, rO[nx].y,-hz), ib0 = new(rI[i].x, rI[i].y,-hz), ib1 = new(rI[nx].x, rI[nx].y,-hz);
                AddFlatQuad(v, t, if0, of0, of1, if1, Vector3.forward);
                AddFlatQuad(v, t, ib0, ib1, ob1, ob0, Vector3.back);
                Vector3 od = new Vector3(rO[i].x + rO[nx].x, rO[i].y + rO[nx].y, 0f).normalized;
                AddFlatQuad(v, t, of0, ob0, ob1, of1, od);
                AddFlatQuad(v, t, if0, if1, ib1, ib0, -od);
            }
            return SaveFlatMesh(name, v, t);
        }

        private static Mesh GetOrCreateFlatDomeMesh(string name, float rad, int segs, int rings)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int r = 0; r < rings; r++)
            {
                float p0 = r / (float)rings * Mathf.PI * 0.5f, p1 = (r + 1) / (float)rings * Mathf.PI * 0.5f;
                for (int s = 0; s < segs; s++)
                {
                    float t0 = s / (float)segs * Mathf.PI * 2f, t1 = (s + 1) / (float)segs * Mathf.PI * 2f;
                    Vector3 a = DomePt(rad, p0, t0), b = DomePt(rad, p0, t1), c = DomePt(rad, p1, t1), d = DomePt(rad, p1, t0);
                    Vector3 od = (a + b + c + d).normalized;
                    if (r == rings - 1) AddFlatTri(v, t, a, b, d, od); else AddFlatQuad(v, t, a, b, c, d, od);
                }
            }
            return SaveFlatMesh(name, v, t);
        }
        private static Vector3 DomePt(float r, float phi, float th) => new Vector3(Mathf.Cos(phi) * r * Mathf.Cos(th), Mathf.Sin(phi) * r, Mathf.Cos(phi) * r * Mathf.Sin(th));

        private static Mesh GetOrCreateGableRoofMesh(string name, float w, float h, float d)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            float hw = w * 0.5f, hd = d * 0.5f;
            Vector3 fl = new(-hw,0,hd), fr = new(hw,0,hd), ft = new(0,h,hd), bl = new(-hw,0,-hd), br = new(hw,0,-hd), bt = new(0,h,-hd);
            AddFlatTri(v, t, fl, fr, ft, Vector3.forward); AddFlatTri(v, t, br, bl, bt, Vector3.back);
            AddFlatQuad(v, t, bl, fl, ft, bt, new Vector3(-1,1,0).normalized); AddFlatQuad(v, t, fr, br, bt, ft, new Vector3(1,1,0).normalized);
            AddFlatQuad(v, t, bl, br, fr, fl, Vector3.down);
            return SaveFlatMesh(name, v, t);
        }

        private static Mesh GetOrCreateFlatIcosahedronMesh()
        {
            string path = $"{MeshesFolder}/Mesh_FlatIcosahedron.asset";
            Mesh ex = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (ex != null) return ex;
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] bv = { new(-1,g,0), new(1,g,0), new(-1,-g,0), new(1,-g,0), new(0,-1,g), new(0,1,g), new(0,-1,-g), new(0,1,-g), new(g,0,-1), new(g,0,1), new(-g,0,-1), new(-g,0,1) };
            for (int i = 0; i < bv.Length; i++) bv[i].Normalize();
            int[] idx = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var v = new List<Vector3>(idx.Length); var t = new List<int>(idx.Length);
            for (int i = 0; i < idx.Length; i++) { v.Add(bv[idx[i]]); t.Add(i); }
            return SaveFlatMesh("Mesh_FlatIcosahedron", v, t);
        }

        private static void AddFlatTri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) { var tmp = b; b = c; c = tmp; }
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        private static void AddFlatQuad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            AddFlatTri(v, t, a, b, c, n); AddFlatTri(v, t, a, c, d, n);
        }
        private static Mesh SaveFlatMesh(string name, List<Vector3> verts, List<int> tris)
        {
            string path = $"{MeshesFolder}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            Mesh m = new Mesh { name = name, vertices = verts.ToArray(), triangles = tris.ToArray() };
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
