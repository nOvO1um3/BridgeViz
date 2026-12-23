using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BridgeViz
{
    public class BridgeInstance
    {
        public GameObject root;
        public List<BridgePart> parts = new List<BridgePart>();
        public ExplodeController explode;
    }

    public class WorldBundle
    {
        public Camera cam;
        public CameraOrbit orbit;
        public Light keyLight;
        public GameObject landscapeRoot;
        public GameObject labRoot;
        public GameObject workshopRoot;
        public GameObject dataHallRoot;
        public GameObject galleryRoot;
        public BridgeInstance labBridge;
        public BridgeInstance workshopBridge;
        public List<ExhibitHotspot> dataHallHotspots = new List<ExhibitHotspot>();
        public List<ExhibitHotspot> galleryHotspots = new List<ExhibitHotspot>();
    }

    public static class SceneFactory
    {
        private static Material woodMat, woodDarkMat, woodLightMat, stoneMat, stoneLightMat, roofMat, goldMat, ringMat, waterMat, waterLightMat, bankMat, hillMat, floorMat, pedestalMat, backdropMat, benchMat;
        private static Material foliageMat, foliageDarkMat, wallMat, lightStripMat, provGoldMat, provTealMat, provBlueMat, provMutedMat, metalMat;
        private static Material propGlowMat, coralMat, bambooMat, reedMat;

        private const string HighDetailPrefabPath = "Models/LangqiaoHighDetail";
        private static GameObject highDetailPrefab;
        private static bool highDetailChecked;
        private const string ScenePropsPath = "Models/SceneProps";
        private static GameObject scenePropsPrefab;
        private static bool scenePropsChecked;
        private static readonly Dictionary<string, Transform> propTemplates = new Dictionary<string, Transform>();
        private const string GalleryBridgesPath = "Models/GalleryBridges";
        private static GameObject galleryBridgesPrefab;
        private static bool galleryBridgesChecked;
        private static readonly Dictionary<string, Transform> galleryBridgeTemplates = new Dictionary<string, Transform>();
        private static readonly Dictionary<string, Material> galleryMatCache = new Dictionary<string, Material>();

        private struct DetailPartDef
        {
            public string id, displayName, materialName, functionText, description, baseHex;
            public Vector3 explodeOffset;
        }

        // 8 个部件 ID 与工坊/实验室交互一一对应；explodeOffset 使用模型自身坐标（米），由根节点统一缩放。
        private static readonly DetailPartDef[] DetailPartDefs =
        {
            new DetailPartDef { id = "foundation", displayName = "01 桥台与基础", materialName = "石材 / 块石", functionText = "把桥面与木拱荷载传到两岸地基。", description = "桥台与基础是廊桥的承重起点，块石砌筑抵御水流冲刷。", explodeOffset = new Vector3(0f, 0f, 0f), baseHex = "#6B726C" },
            new DetailPartDef { id = "arch_lower", displayName = "02 下拱 · 三节苗", materialName = "杉木 / 拱骨", functionText = "作为编木拱的第一层拱骨，承受桥面传来的竖向荷载。", description = "三节苗由短木与长木相接，是编木拱系统的基础层。", explodeOffset = new Vector3(0f, 1.4f, -4.0f), baseHex = "#6E4326" },
            new DetailPartDef { id = "arch_upper", displayName = "03 上拱 · 五节苗", materialName = "杉木 / 拱骨", functionText = "与下拱交错穿插，形成互承体系，把集中荷载分散到拱架。", description = "五节苗与三节苗上下交织，节点相互挤压，使木拱成为整体。", explodeOffset = new Vector3(0f, 3.0f, 4.0f), baseHex = "#9A6238" },
            new DetailPartDef { id = "beams", displayName = "04 横梁与穿插木", materialName = "杉木 / 横木", functionText = "连接两侧拱架与立柱，保证横向稳定。", description = "横梁将两侧拱架连成整体，并把桥面荷载分配给拱骨。", explodeOffset = new Vector3(0f, 4.4f, 0f), baseHex = "#6E4326" },
            new DetailPartDef { id = "deck", displayName = "05 桥面与桥板", materialName = "木板 / 桥面", functionText = "形成人行通道，并把荷载传给横梁与拱骨。", description = "桥面板铺设在横梁之上，是行人直接接触的界面。", explodeOffset = new Vector3(0f, 5.0f, 0f), baseHex = "#C08A55" },
            new DetailPartDef { id = "columns", displayName = "06 廊屋立柱", materialName = "杉木 / 立柱", functionText = "支撑屋顶、形成廊屋空间，同时保护桥面与木拱免受雨水侵蚀。", description = "廊屋立柱把屋顶荷载传至桥面与拱架，形成“桥上有屋”的形制。", explodeOffset = new Vector3(0f, 6.0f, 0f), baseHex = "#9A6238" },
            new DetailPartDef { id = "roof", displayName = "07 屋顶", materialName = "青瓦 / 木构", functionText = "遮风避雨，延长木构寿命，也是廊桥最具识别度的外观轮廓。", description = "屋面覆盖在廊屋之上，保护木构主体免受日晒雨淋。", explodeOffset = new Vector3(0f, 8.4f, 0f), baseHex = "#2B3B3A" },
            new DetailPartDef { id = "railing", displayName = "08 栏杆与护栏", materialName = "杉木 / 栏杆", functionText = "保障行人安全，同时界定廊屋内部空间。", description = "栏杆与立柱共同构成廊屋的边界，也强化了廊桥的线性轮廓。", explodeOffset = new Vector3(0f, 5.6f, -2.6f), baseHex = "#6E4326" }
        };

        public static WorldBundle CreateWorld()
        {
            var bundle = new WorldBundle();
            SetupMaterials();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.36f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.10f, 0.20f, 0.18f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.012f;

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiKit.Hex("#0C1B18");
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 240f;
            camGo.transform.position = new Vector3(0f, 6f, -16f);
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.renderShadows = true;
            camGo.AddComponent<AudioListener>();
            var orbit = camGo.AddComponent<CameraOrbit>();
            orbit.target = new Vector3(0f, 2.4f, 0f);
            orbit.distance = 17f;
            orbit.yaw = 24f;
            orbit.pitch = 11f;
            orbit.autoRotate = true;
            bundle.cam = cam;
            bundle.orbit = orbit;

            // Key light
            var lightGo = new GameObject("Key Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.88f, 0.72f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            bundle.keyLight = light;
            Shader.SetGlobalVector("_BridgeSunDir", -lightGo.transform.forward);
            Shader.SetGlobalColor("_BridgeSunColor", light.color * light.intensity);
            Shader.SetGlobalColor("_BridgeAmbient", RenderSettings.ambientLight);

            bundle.landscapeRoot = BuildLandscape();
            bundle.labRoot = BuildLab(bundle, out bundle.labBridge);
            bundle.workshopRoot = BuildWorkshop(bundle, out bundle.workshopBridge);
            bundle.dataHallRoot = BuildDataHall(bundle);
            bundle.galleryRoot = BuildGallery(bundle);
            return bundle;
        }

        private static void SetupMaterials()
        {
            woodMat = MakeLit("M_Wood", UiKit.Hex("#9A6238"), 0.28f);
            woodDarkMat = MakeLit("M_WoodDark", UiKit.Hex("#6E4326"), 0.24f);
            woodLightMat = MakeLit("M_WoodLight", UiKit.Hex("#C08A55"), 0.30f);
            stoneMat = MakeLit("M_Stone", UiKit.Hex("#7B827C"), 0.22f);
            stoneLightMat = MakeLit("M_StoneLight", UiKit.Hex("#A6ADA4"), 0.26f);
            roofMat = MakeLit("M_Roof", UiKit.Hex("#2B3B3A"), 0.36f);
            goldMat = MakeLit("M_Gold", UiKit.Hex("#D8B25A"), 0.45f, 0.2f, UiKit.Hex("#D8B25A") * 0.75f);
            ringMat = MakeLit("M_Gold", UiKit.Hex("#8C7A45"), 0.45f, 0.2f, UiKit.Hex("#D8B25A") * 0.16f);
            var waterFlowBase = Resources.Load<Material>("Materials/M_WaterFlow");
            waterMat = waterFlowBase != null ? new Material(waterFlowBase) : MakeLit("M_Water", UiKit.Hex("#143F42"), 0.92f, 0.05f);
            waterMat.name = "M_WaterFlow";
            waterLightMat = MakeLit("M_WaterLight", UiKit.Hex("#3D8A84"), 0.95f, 0.08f, UiKit.Hex("#2E7773") * 0.30f);
            bankMat = MakeLit("M_Bank", UiKit.Hex("#29483A"), 0.18f);
            hillMat = MakeLit("M_Hill", UiKit.Hex("#152E2A"), 0.12f);
            floorMat = MakeLit("M_LabFloor", UiKit.Hex("#101C19"), 0.62f);
            pedestalMat = MakeLit("M_Pedestal", UiKit.Hex("#22342E"), 0.42f);
            backdropMat = MakeLit("M_Backdrop", UiKit.Hex("#15251F"), 0.12f);
            benchMat = MakeLit("M_Bench", UiKit.Hex("#3A2A1C"), 0.24f);
            foliageMat = MakeLit("M_Foliage", UiKit.Hex("#2C5B49"), 0.14f);
            foliageDarkMat = MakeLit("M_FoliageDark", UiKit.Hex("#204438"), 0.12f);
            wallMat = MakeLit("M_HallWall", UiKit.Hex("#0D1B18"), 0.16f);
            lightStripMat = MakeLit("M_LightStrip", UiKit.Hex("#8FD7C2"), 0.2f, 0f, UiKit.Hex("#55B79E") * 0.85f);
            provGoldMat = MakeLit("M_DataGold", UiKit.Hex("#B98B3F"), 0.46f, 0.22f);
            provTealMat = MakeLit("M_DataTeal", UiKit.Hex("#2E7D6B"), 0.44f, 0.12f);
            provBlueMat = MakeLit("M_DataBlue", UiKit.Hex("#3F7890"), 0.44f, 0.12f);
            provMutedMat = MakeLit("M_DataMuted", UiKit.Hex("#5E746C"), 0.36f, 0.05f);
            metalMat = MakeLit("M_Metal", UiKit.Hex("#9AA3A0"), 0.68f, 0.55f);
            propGlowMat = MakeLit("M_LanternGlow", UiKit.Hex("#FFD9A0"), 0.38f, 0f, UiKit.Hex("#FF9E4D") * 1.15f);
            coralMat = MakeLit("M_Coral", UiKit.Hex("#9E3A2E"), 0.30f);
            bambooMat = MakeLit("M_Bamboo", UiKit.Hex("#4C7A4F"), 0.20f);
            reedMat = MakeLit("M_Reed", UiKit.Hex("#A08C58"), 0.16f);
        }

        private static Material MakeLit(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            var baseMat = Resources.Load<Material>("Materials/" + name);
            Material mat;
            if (baseMat != null)
            {
                mat = new Material(baseMat);
            }
            else
            {
                var shader = Shader.Find("BridgeViz/StylizedLit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
            }
            mat.name = name;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission ?? Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return mat;
        }

        private static GameObject CreatePrimitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
            }
            return go;
        }

        private static GameObject BuildLandscape()
        {
            var root = new GameObject("LandscapeRoot");
            // Water
            CreatePrimitive(root.transform, PrimitiveType.Plane, "溪流", new Vector3(0f, -0.05f, 0f), Quaternion.identity, new Vector3(16f, 1f, 16f), waterMat, false);
            // Banks
            CreatePrimitive(root.transform, PrimitiveType.Cube, "左岸", new Vector3(-10f, 0.3f, 0f), Quaternion.identity, new Vector3(7f, 0.9f, 34f), bankMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "右岸", new Vector3(10f, 0.3f, 0f), Quaternion.identity, new Vector3(7f, 0.9f, 34f), bankMat, false);
            // 石砌驳岸，让桥台与两岸自然衔接
            CreatePrimitive(root.transform, PrimitiveType.Cube, "左岸驳岸", new Vector3(-6.55f, 0.20f, 0f), Quaternion.identity, new Vector3(0.45f, 0.52f, 34f), stoneMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "右岸驳岸", new Vector3(6.55f, 0.20f, 0f), Quaternion.identity, new Vector3(0.45f, 0.52f, 34f), stoneMat, false);
            // 远处山峦：用柔和起伏的圆丘代替生硬的斜方块，在雾气中形成层次
            CreatePrimitive(root.transform, PrimitiveType.Sphere, "远山_01", new Vector3(-26f, 1.8f, 40f), Quaternion.identity, new Vector3(38f, 12f, 24f), hillMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Sphere, "远山_02", new Vector3(-4f, 2.4f, 46f), Quaternion.identity, new Vector3(34f, 15f, 26f), hillMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Sphere, "远山_03", new Vector3(20f, 2.0f, 42f), Quaternion.identity, new Vector3(36f, 13f, 24f), hillMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Sphere, "远山_04", new Vector3(42f, 1.6f, 46f), Quaternion.identity, new Vector3(30f, 11f, 22f), hillMat, false);
            // 水面波纹带：沿溪流方向的浅色流光细带，由 WaterMotion 驱动向下游持续漂移
            var ripples = new List<Transform>();
            float[] rippleX = { -2.4f, 2.8f, -1.1f, 3.6f, -3.8f, 0.6f, -4.6f, 4.5f, 1.7f, -0.4f, 3.1f, -2.9f, 0.1f, -1.9f, 4.9f };
            float[] rippleZ = { -3.4f, -5.2f, -7.0f, -8.4f, 5.2f, 8.6f, 1.4f, 3.3f, -1.7f, 6.4f, -10.2f, 10.4f, 2.4f, 9.2f, -6.3f };
            float[] rippleLen = { 2.6f, 3.4f, 2.2f, 1.8f, 2.4f, 3.8f, 1.6f, 2.9f, 2.1f, 3.3f, 1.7f, 2.5f, 3.1f, 1.9f, 2.7f };
            float[] rippleYaw = { 4f, -5f, 3f, -7f, 5f, -2f, 6f, -4f, 2f, -6f, 3f, -3f, 5f, -5f, 4f };
            for (int i = 0; i < rippleX.Length; i++)
            {
                var r = CreatePrimitive(root.transform, PrimitiveType.Cube, "水纹_" + (i + 1).ToString("00"),
                    new Vector3(rippleX[i], -0.036f, rippleZ[i]), Quaternion.Euler(0f, rippleYaw[i], 0f),
                    new Vector3(0.055f, 0.010f, rippleLen[i]), waterLightMat, false);
                ripples.Add(r.transform);
            }
            // 岸边石块
            AddRock(root.transform, new Vector3(-6.35f, 0.36f, -4.6f), new Vector3(0.8f, 0.42f, 0.9f), 12f);
            AddRock(root.transform, new Vector3(-6.15f, 0.32f, -1.2f), new Vector3(0.55f, 0.34f, 0.7f), -18f);
            AddRock(root.transform, new Vector3(6.35f, 0.34f, -5.4f), new Vector3(0.7f, 0.38f, 0.85f), 24f);
            AddRock(root.transform, new Vector3(6.2f, 0.30f, 2.2f), new Vector3(0.6f, 0.32f, 0.65f), -8f);
            // 两岸树丛：把视线收束到廊桥主体，同时补足山水空间层次
            AddTree(root.transform, new Vector3(-10.9f, 0.75f, 5.6f), 3.7f, 1.9f, foliageMat);
            AddTree(root.transform, new Vector3(-12.2f, 0.75f, 10.4f), 3.1f, 1.6f, foliageDarkMat);
            AddTree(root.transform, new Vector3(-11.8f, 0.75f, -3.8f), 3.3f, 1.7f, foliageDarkMat);
            AddTree(root.transform, new Vector3(-9.4f, 0.75f, 11.8f), 2.7f, 1.4f, foliageMat);
            AddTree(root.transform, new Vector3(10.8f, 0.75f, 5.2f), 3.6f, 1.8f, foliageMat);
            AddTree(root.transform, new Vector3(12.1f, 0.75f, 9.6f), 3.0f, 1.5f, foliageDarkMat);
            AddTree(root.transform, new Vector3(11.9f, 0.75f, -4.2f), 3.2f, 1.65f, foliageDarkMat);
            AddTree(root.transform, new Vector3(9.2f, 0.75f, 12.2f), 2.6f, 1.35f, foliageMat);
            // —— Blender 道具套件：乌篷船、芦苇、石灯、松树与竹丛，让山水场景更完整 ——
            var boat = SpawnProp(root.transform, "Boat", new Vector3(2.7f, -0.035f, -5.2f), Quaternion.Euler(0f, 72f, 0f), 0.95f);
            // 水景动画：船身轻微浮沉、漂移，水纹顺流循环移动
            var waterMotion = root.AddComponent<WaterMotion>();
            waterMotion.boat = boat != null ? boat.transform : null;
            waterMotion.ripples = ripples.ToArray();
            SpawnProp(root.transform, "ReedClump", new Vector3(5.55f, -0.04f, -6.7f), Quaternion.Euler(0f, 24f, 0f), 0.98f);
            SpawnProp(root.transform, "ReedClump", new Vector3(5.95f, -0.04f, -4.1f), Quaternion.Euler(0f, 130f, 0f), 0.82f);
            SpawnProp(root.transform, "ReedClump", new Vector3(6.05f, -0.04f, -1.9f), Quaternion.Euler(0f, 210f, 0f), 0.90f);
            SpawnProp(root.transform, "ReedClump", new Vector3(-5.85f, -0.04f, -5.6f), Quaternion.Euler(0f, 70f, 0f), 0.90f);
            SpawnProp(root.transform, "ReedClump", new Vector3(-5.95f, -0.04f, -2.6f), Quaternion.Euler(0f, 160f, 0f), 0.82f);
            SpawnProp(root.transform, "StoneLantern", new Vector3(7.95f, 0.75f, -3.9f), Quaternion.Euler(0f, 12f, 0f), 1.0f);
            SpawnProp(root.transform, "StoneLantern", new Vector3(-7.95f, 0.75f, -3.9f), Quaternion.Euler(0f, -10f, 0f), 1.0f);
            AddPointLight(root.transform, "石灯暖光_R", new Vector3(7.95f, 1.85f, -3.9f), new Color(1f, 0.72f, 0.42f), 2.4f, 6.5f);
            AddPointLight(root.transform, "石灯暖光_L", new Vector3(-7.95f, 1.85f, -3.9f), new Color(1f, 0.72f, 0.42f), 2.0f, 6.5f);
            SpawnProp(root.transform, "PineTree", new Vector3(-14.6f, 0.75f, 4.0f), Quaternion.Euler(0f, 25f, 0f), 1.15f);
            SpawnProp(root.transform, "PineTree", new Vector3(-13.4f, 0.75f, 10.2f), Quaternion.Euler(0f, 110f, 0f), 1.0f);
            SpawnProp(root.transform, "PineTree", new Vector3(13.9f, 0.75f, 3.4f), Quaternion.Euler(0f, 65f, 0f), 1.2f);
            SpawnProp(root.transform, "PineTree", new Vector3(15.2f, 0.75f, 9.4f), Quaternion.Euler(0f, 150f, 0f), 1.05f);
            SpawnProp(root.transform, "BambooClump", new Vector3(8.8f, 0.75f, 3.4f), Quaternion.Euler(0f, 35f, 0f), 1.0f);
            SpawnProp(root.transform, "BambooClump", new Vector3(-8.9f, 0.75f, 2.2f), Quaternion.Euler(0f, 140f, 0f), 1.05f);
            SpawnProp(root.transform, "BambooClump", new Vector3(12.4f, 0.75f, -1.2f), Quaternion.Euler(0f, 210f, 0f), 0.95f);
            // Bridge（景观模式隐藏展示底座，让桥台自然落在两岸之间）
            BuildBridge(root.transform, new Vector3(0f, -0.03f, 0f), 1f, 0.42f, true);
            return root;
        }

        private static void AddTree(Transform parent, Vector3 basePos, float height, float spread, Material foliage)
        {
            float trunkH = height * 0.42f;
            CreatePrimitive(parent, PrimitiveType.Cylinder, "树干", basePos + new Vector3(0f, trunkH * 0.5f, 0f), Quaternion.identity, new Vector3(0.16f, trunkH * 0.5f, 0.16f), woodDarkMat, false);
            CreatePrimitive(parent, PrimitiveType.Sphere, "树冠_下", basePos + new Vector3(0f, height * 0.56f, 0f), Quaternion.identity, new Vector3(spread, height * 0.42f, spread), foliage, false);
            CreatePrimitive(parent, PrimitiveType.Sphere, "树冠_中", basePos + new Vector3(0.12f * spread, height * 0.76f, 0.08f * spread), Quaternion.identity, new Vector3(spread * 0.82f, height * 0.38f, spread * 0.82f), foliage, false);
            CreatePrimitive(parent, PrimitiveType.Sphere, "树冠_上", basePos + new Vector3(-0.1f * spread, height * 0.94f, 0f), Quaternion.identity, new Vector3(spread * 0.58f, height * 0.3f, spread * 0.58f), foliage, false);
        }

        private static void AddRock(Transform parent, Vector3 pos, Vector3 scale, float yaw)
        {
            CreatePrimitive(parent, PrimitiveType.Sphere, "岸石", pos, Quaternion.Euler(0f, yaw, 8f), scale, stoneMat, false);
        }

        private static GameObject BuildLab(WorldBundle bundle, out BridgeInstance bridge)
        {
            var root = new GameObject("LabRoot");
            CreatePrimitive(root.transform, PrimitiveType.Plane, "展厅地面", new Vector3(0f, -0.03f, 0f), Quaternion.identity, new Vector3(5f, 1f, 5f), floorMat, false);
            // 仅保留地面与背景墙，避免大面积圆形展台在透视下像一块阴影
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "展台外环", new Vector3(0f, -0.018f, 0f), Quaternion.identity, new Vector3(11.2f, 0.008f, 11.2f), ringMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "展台内盘", new Vector3(0f, -0.010f, 0f), Quaternion.identity, new Vector3(10.9f, 0.008f, 10.9f), pedestalMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "背景墙", new Vector3(0f, 7f, 11f), Quaternion.identity, new Vector3(38f, 16f, 0.3f), backdropMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "灯带_L", new Vector3(-11.5f, 5.6f, 10.7f), Quaternion.identity, new Vector3(0.10f, 8.6f, 0.08f), lightStripMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "灯带_R", new Vector3(11.5f, 5.6f, 10.7f), Quaternion.identity, new Vector3(0.10f, 8.6f, 0.08f), lightStripMat, false);
            MakeTextCanvas(root.transform, "LabWallTitle", new Vector3(0f, 8.9f, 10.72f), new Vector2(900f, 110f), 0.0065f, null,
                "STRUCTURE LAB  ·  三节苗与五节苗的互承体系", 28f, UiKit.Gold, false, TextAlignmentOptions.Center, true);
            // 展墙木格栅 + 两侧悬吊宫灯，补足实验室的空间陈设
            SpawnProp(root.transform, "LatticePanel", new Vector3(-10.5f, 1.35f, 10.72f), Quaternion.identity, 1.25f);
            SpawnProp(root.transform, "LatticePanel", new Vector3(10.5f, 1.35f, 10.72f), Quaternion.identity, 1.25f);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive(root.transform, PrimitiveType.Cylinder, "宫灯吊线_" + side, new Vector3(side * 6.6f, 10.2f, 6.2f), Quaternion.identity, new Vector3(0.025f, 1.55f, 0.025f), woodDarkMat, false);
                SpawnProp(root.transform, "Lantern", new Vector3(side * 6.6f, 8.75f, 6.2f), Quaternion.identity, 1.22f);
                AddPointLight(root.transform, "宫灯暖光_" + side, new Vector3(side * 6.6f, 7.6f, 6.2f), new Color(1f, 0.70f, 0.40f), 2.6f, 7.5f);
            }

            var fill1 = new GameObject("LabLightWarm");
            fill1.transform.SetParent(root.transform, false);
            fill1.transform.localPosition = new Vector3(-6f, 6f, -4f);
            var l1 = fill1.AddComponent<Light>();
            l1.type = LightType.Point; l1.color = new Color(1f, 0.82f, 0.62f); l1.intensity = 7f; l1.range = 20f;

            var fill2 = new GameObject("LabLightCool");
            fill2.transform.SetParent(root.transform, false);
            fill2.transform.localPosition = new Vector3(6f, 5f, -3f);
            var l2 = fill2.AddComponent<Light>();
            l2.type = LightType.Point; l2.color = new Color(0.55f, 0.82f, 0.78f); l2.intensity = 5f; l2.range = 18f;

            bridge = BuildBridge(root.transform, new Vector3(0f, 0.08f, 0f), 1.1f, 0.38f, false);
            return root;
        }

        private static GameObject BuildWorkshop(WorldBundle bundle, out BridgeInstance bridge)
        {
            var root = new GameObject("WorkshopRoot");
            CreatePrimitive(root.transform, PrimitiveType.Plane, "工坊地面", new Vector3(0f, -0.03f, 0f), Quaternion.identity, new Vector3(4f, 1f, 4f), floorMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "木工台", new Vector3(0f, -0.16f, 0f), Quaternion.identity, new Vector3(19f, 0.3f, 8f), benchMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "工坊背景墙", new Vector3(0f, 6f, 9f), Quaternion.identity, new Vector3(30f, 14f, 0.3f), backdropMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "木料_01", new Vector3(-8f, 0.35f, 2.7f), Quaternion.Euler(0f, 12f, 90f), new Vector3(0.32f, 4.5f, 0.32f), woodDarkMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "木料_02", new Vector3(-7.2f, 0.35f, 2.9f), Quaternion.Euler(0f, 8f, 90f), new Vector3(0.28f, 4f, 0.28f), woodLightMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "木料_03", new Vector3(-8.6f, 0.20f, 3.1f), Quaternion.Euler(0f, 18f, 90f), new Vector3(0.22f, 3.6f, 0.22f), woodMat, false);
            // 靠墙木料架与备料
            CreatePrimitive(root.transform, PrimitiveType.Cube, "木料架_横板", new Vector3(7.6f, 2.4f, 8.55f), Quaternion.identity, new Vector3(5.2f, 0.14f, 0.5f), woodDarkMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "木料架_立板", new Vector3(7.6f, 4.0f, 8.55f), Quaternion.identity, new Vector3(5.2f, 0.14f, 0.5f), woodDarkMat, false);
            for (int i = 0; i < 5; i++)
                CreatePrimitive(root.transform, PrimitiveType.Cube, "备料_" + i, new Vector3(5.45f + i * 1.05f, 2.72f + (i % 2) * 0.10f, 8.48f), Quaternion.Euler(0f, 0f, 88f), new Vector3(0.26f, 3.6f, 0.26f), i % 2 == 0 ? woodLightMat : woodMat, false);
            // 墙上工具：锯、木槌、凿子与角尺
            CreatePrimitive(root.transform, PrimitiveType.Cube, "工具板", new Vector3(-7.8f, 4.2f, 8.78f), Quaternion.identity, new Vector3(5.4f, 1.9f, 0.10f), MakeLit("M_ToolBoard", UiKit.Hex("#1D2B24"), 0.2f), false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "手锯_锯片", new Vector3(-8.6f, 4.55f, 8.68f), Quaternion.Euler(0f, 0f, -8f), new Vector3(1.5f, 0.34f, 0.05f), metalMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "手锯_手柄", new Vector3(-9.42f, 4.45f, 8.68f), Quaternion.Euler(0f, 0f, -8f), new Vector3(0.46f, 0.28f, 0.12f), woodLightMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "木槌_槌头", new Vector3(-6.9f, 4.6f, 8.68f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.34f, 0.34f, 0.34f), woodDarkMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "木槌_柄", new Vector3(-6.9f, 3.95f, 8.68f), Quaternion.identity, new Vector3(0.10f, 0.42f, 0.10f), woodLightMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "凿子_01", new Vector3(-5.7f, 4.35f, 8.68f), Quaternion.identity, new Vector3(0.07f, 0.55f, 0.07f), metalMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "角尺", new Vector3(-5.05f, 4.25f, 8.68f), Quaternion.Euler(0f, 0f, 6f), new Vector3(0.10f, 1.0f, 0.06f), metalMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "角尺_横", new Vector3(-5.28f, 3.82f, 8.68f), Quaternion.identity, new Vector3(0.55f, 0.10f, 0.06f), metalMat, false);
            // 吊灯：两盏暖光工坊灯
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive(root.transform, PrimitiveType.Cylinder, "吊灯_线", new Vector3(side * 6.4f, 8.0f, 2.6f), Quaternion.identity, new Vector3(0.04f, 2.2f, 0.04f), metalMat, false);
                CreatePrimitive(root.transform, PrimitiveType.Cylinder, "吊灯_罩", new Vector3(side * 6.4f, 5.65f, 2.6f), Quaternion.identity, new Vector3(1.15f, 0.16f, 1.15f), roofMat, false);
                CreatePrimitive(root.transform, PrimitiveType.Sphere, "吊灯_灯泡", new Vector3(side * 6.4f, 5.45f, 2.6f), Quaternion.identity, new Vector3(0.34f, 0.34f, 0.34f), goldMat, false);
            }
            MakeTextCanvas(root.transform, "WorkshopBoard", new Vector3(7.8f, 6.7f, 8.78f), new Vector2(520f, 150f), 0.0062f, new Color(0.05f, 0.10f, 0.08f, 0.92f),
                "<color=#D8B25A><b>廊桥营造</b></color>\n<size=80%>选木 · 编拱 · 架桥 · 铺面 · 建廊</size>", 28f, UiKit.Cream, false, TextAlignmentOptions.Center, false);

            // 宫灯与木料堆：把吊灯换成六角宫灯，角落补一堆待用圆木
            SpawnProp(root.transform, "Lantern", new Vector3(-6.4f, 5.42f, 2.6f), Quaternion.identity, 1.02f);
            SpawnProp(root.transform, "Lantern", new Vector3(6.4f, 5.42f, 2.6f), Quaternion.identity, 1.02f);
            SpawnProp(root.transform, "LogPile", new Vector3(-6.3f, 0.0f, 6.5f), Quaternion.Euler(0f, 14f, 0f), 1.0f);
            SpawnProp(root.transform, "LatticePanel", new Vector3(3.4f, 3.15f, 8.68f), Quaternion.identity, 1.02f);

            var fill = new GameObject("WorkshopLight");
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(-2f, 6f, -5f);
            var l = fill.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.78f, 0.52f); l.intensity = 8f; l.range = 22f;

            bridge = BuildBridge(root.transform, new Vector3(0f, 0.06f, 0f), 0.88f, 0.34f, false);
            return root;
        }

        // ---------------------------------------------------------------- 数据展厅（3D 数据柱 + 悬浮面板 + 时间轴墙）

        private static GameObject BuildDataHall(WorldBundle bundle)
        {
            var root = new GameObject("DataHallRoot");
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "展厅地面", new Vector3(0f, -0.08f, 3f), Quaternion.identity, new Vector3(44f, 0.08f, 44f), floorMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "地面光环_外", new Vector3(0f, 0.004f, 1f), Quaternion.identity, new Vector3(13.6f, 0.006f, 13.6f), ringMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, "地面光环_内", new Vector3(0f, 0.010f, 1f), Quaternion.identity, new Vector3(13.2f, 0.006f, 13.2f), floorMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "展厅背景墙", new Vector3(0f, 6.0f, 8.9f), Quaternion.identity, new Vector3(32f, 13.0f, 0.4f), wallMat, false);
            for (int i = -2; i <= 2; i++)
                CreatePrimitive(root.transform, PrimitiveType.Cube, "背景灯带_" + i, new Vector3(i * 5.3f, 5.4f, 8.65f), Quaternion.identity, new Vector3(0.08f, 9.6f, 0.06f), lightStripMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "顶部长灯", new Vector3(0f, 9.8f, 3.2f), Quaternion.identity, new Vector3(13f, 0.06f, 0.12f), lightStripMat, false);

            var stats = BridgeRepository.ProvinceStats;
            float[] xs = { -4.6f, -1.55f, 1.55f, 4.7f };
            Material[] mats = { provGoldMat, provTealMat, provBlueMat, provMutedMat };
            Color[] cols = { UiKit.Hex("#B98B3F"), UiKit.Hex("#2E7D6B"), UiKit.Hex("#3F7890"), UiKit.Hex("#5E746C") };
            int max = 1;
            for (int i = 0; i < stats.Count; i++) if (stats[i].count > max) max = stats[i].count;

            for (int i = 0; i < stats.Count && i < xs.Length; i++)
            {
                var s = stats[i];
                float h = 0.55f + s.count / (float)max * 3.65f;
                CreatePrimitive(root.transform, PrimitiveType.Cube, "柱基座_" + i, new Vector3(xs[i], 0.14f, 0f), Quaternion.identity, new Vector3(1.62f, 0.28f, 1.62f), pedestalMat, false);
                CreatePrimitive(root.transform, PrimitiveType.Cube, "柱基座台面_" + i, new Vector3(xs[i], 0.31f, 0f), Quaternion.identity, new Vector3(1.80f, 0.06f, 1.80f), stoneMat, false);

                var exhibit = new GameObject("Exhibit_" + s.name);
                exhibit.transform.SetParent(root.transform, false);
                exhibit.transform.localPosition = new Vector3(xs[i], 0f, 0f);

                var body = CreatePrimitive(exhibit.transform, PrimitiveType.Cube, "柱体", new Vector3(0f, 0.34f + h * 0.5f, 0f), Quaternion.identity, new Vector3(0.95f, h, 0.95f), mats[i], true);
                CreatePrimitive(exhibit.transform, PrimitiveType.Cube, "柱帽", new Vector3(0f, 0.34f + h + 0.04f, 0f), Quaternion.identity, new Vector3(1.07f, 0.08f, 1.07f), goldMat, false);
                var glow = CreatePrimitive(exhibit.transform, PrimitiveType.Cylinder, "柱脚光环", new Vector3(0f, 0.345f, 0f), Quaternion.identity, new Vector3(2.05f, 0.008f, 2.05f), ringMat, false);

                var hot = exhibit.AddComponent<ExhibitHotspot>();
                hot.kind = "province";
                hot.id = s.name;
                hot.baseColor = cols[i];
                hot.highlightRenderers = new[] { body.GetComponent<Renderer>(), glow.GetComponent<Renderer>() };
                bundle.dataHallHotspots.Add(hot);

                MakeTextCanvas(exhibit.transform, "省域标签", new Vector3(0f, 0.34f + h + 0.68f, 0f), new Vector2(360f, 150f), 0.0062f, new Color(0.03f, 0.07f, 0.06f, 0.82f),
                    "<b>" + s.name + "</b>\n<size=76%><color=#D8B25A>" + s.count.ToString("N0") + " 座</color></size>", 30f, UiKit.Cream, false, TextAlignmentOptions.Center, true);
            }

            // 时间轴墙：展示 8 条演示样本的年代分布，明确标注“演示样本”；整组上移到柱顶标签上方，避免遮挡柱体
            CreatePrimitive(root.transform, PrimitiveType.Cube, "时间轴墙板", new Vector3(0f, 6.02f, 7.75f), Quaternion.identity, new Vector3(10.4f, 3.60f, 0.18f), backdropMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "时间轴墙_上框", new Vector3(0f, 7.83f, 7.6f), Quaternion.identity, new Vector3(10.2f, 0.06f, 0.08f), ringMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "时间轴墙_下框", new Vector3(0f, 4.22f, 7.6f), Quaternion.identity, new Vector3(10.2f, 0.06f, 0.08f), ringMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "时间轴线", new Vector3(0f, 5.14f, 7.40f), Quaternion.identity, new Vector3(9.2f, 0.035f, 0.06f), goldMat, false);
            MakeTextCanvas(root.transform, "时间轴标题", new Vector3(0f, 7.42f, 7.52f), new Vector2(940f, 90f), 0.0074f, null,
                "时间轴墙  ·  演示样本年代分布（共 8 条）", 34f, UiKit.Gold, true, TextAlignmentOptions.Center, true);

            string[] eras = { "唐", "宋", "元", "明", "清", "近现代" };
            for (int i = 0; i < eras.Length; i++)
            {
                int count = 0;
                foreach (var b in BridgeRepository.Bridges) if (b.era == eras[i]) count++;
                float x = -3.6f + i * 1.44f;
                float h = count > 0 ? 0.18f + count * 0.36f : 0.10f;
                var barMat = count <= 0 ? provMutedMat : (count >= 3 ? provGoldMat : provTealMat);
                CreatePrimitive(root.transform, PrimitiveType.Cube, "年代柱_" + eras[i], new Vector3(x, 5.14f + h * 0.5f, 7.32f), Quaternion.identity, new Vector3(0.34f, h, 0.34f), barMat, false);
                MakeTextCanvas(root.transform, "年代标签_" + eras[i], new Vector3(x, 4.66f, 7.24f), new Vector2(214f, 112f), 0.0065f, new Color(0.03f, 0.07f, 0.06f, 0.78f),
                    "<b>" + eras[i] + "</b> <size=72%>" + count + "条</size>", 25f, UiKit.Cream, false, TextAlignmentOptions.Center, true);
            }

            AddPointLight(root.transform, "展厅暖光", new Vector3(-5.4f, 5.4f, -3f), new Color(1f, 0.80f, 0.55f), 7f, 23f);
            AddPointLight(root.transform, "展厅冷光", new Vector3(5.4f, 5.4f, -3f), new Color(0.60f, 0.86f, 0.90f), 6f, 23f);
            AddPointLight(root.transform, "时间轴补光", new Vector3(0f, 6.2f, 4.4f), new Color(1f, 0.84f, 0.62f), 5.5f, 20f);

            // 展厅建筑框架：梁架、立柱、木格栅墙与悬吊宫灯，让“三维展厅”真正成厅
            CreatePrimitive(root.transform, PrimitiveType.Cube, "顶梁_前", new Vector3(0f, 9.06f, 2.0f), Quaternion.identity, new Vector3(21f, 0.34f, 0.46f), woodDarkMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "顶梁_后", new Vector3(0f, 9.06f, 5.8f), Quaternion.identity, new Vector3(21f, 0.34f, 0.46f), woodDarkMat, false);
            for (int side = -1; side <= 1; side += 2)
                CreatePrimitive(root.transform, PrimitiveType.Cube, "侧梁_" + side, new Vector3(side * 9.2f, 9.06f, 3.9f), Quaternion.identity, new Vector3(0.36f, 0.34f, 13.5f), woodDarkMat, false);
            SpawnProp(root.transform, "HallColumn", new Vector3(-9.4f, 0f, 1.4f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "HallColumn", new Vector3(-9.4f, 0f, 5.4f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "HallColumn", new Vector3(9.0f, 0f, 1.4f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "HallColumn", new Vector3(9.0f, 0f, 5.4f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "LatticePanel", new Vector3(-7.7f, 1.4f, 8.58f), Quaternion.identity, 1.35f);
            SpawnProp(root.transform, "LatticePanel", new Vector3(7.3f, 1.4f, 8.58f), Quaternion.identity, 1.35f);
            for (int side = -1; side <= 1; side += 2)
            {
                float lx = side < 0 ? -6.1f : 5.7f;
                CreatePrimitive(root.transform, PrimitiveType.Cylinder, "展厅宫灯吊线_" + side, new Vector3(lx, 8.76f, 3.4f), Quaternion.identity, new Vector3(0.025f, 0.31f, 0.025f), woodDarkMat, false);
                SpawnProp(root.transform, "Lantern", new Vector3(lx, 8.45f, 3.4f), Quaternion.identity, 1.32f);
                AddPointLight(root.transform, "展厅宫灯光_" + side, new Vector3(lx, 7.3f, 3.4f), new Color(1f, 0.68f, 0.38f), 2.8f, 8.5f);
            }
            return root;
        }

        // ---------------------------------------------------------------- 图鉴长廊（4 种桥型的 3D 展台）

        private static GameObject BuildGallery(WorldBundle bundle)
        {
            var root = new GameObject("GalleryRoot");
            CreatePrimitive(root.transform, PrimitiveType.Plane, "长廊地面", new Vector3(0f, -0.03f, 2.2f), Quaternion.identity, new Vector3(4.2f, 1f, 4.8f), floorMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "长廊背景墙", new Vector3(0f, 6.0f, 8.9f), Quaternion.identity, new Vector3(34f, 13.0f, 0.4f), wallMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "长廊踢脚线", new Vector3(0f, 0.10f, 8.62f), Quaternion.identity, new Vector3(33.6f, 0.10f, 0.10f), ringMat, false);
            for (int i = -2; i <= 2; i++)
                CreatePrimitive(root.transform, PrimitiveType.Cube, "长廊灯带_" + i, new Vector3(i * 5.2f, 5.4f, 8.65f), Quaternion.identity, new Vector3(0.08f, 9.6f, 0.06f), lightStripMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "长廊顶部灯槽", new Vector3(0f, 9.8f, 2.8f), Quaternion.identity, new Vector3(17f, 0.06f, 0.14f), lightStripMat, false);

            float[] xs = { -5.2f, -1.75f, 1.75f, 5.2f };
            string[] titles = { "木拱廊桥", "风雨桥", "石拱廊桥", "平廊桥" };
            string[] subs = { "三节苗 · 五节苗编木拱", "侗族桥亭 · 长廊", "石拱券 · 木廊屋", "梁桥 · 廊屋" };
            Color[] cols = { UiKit.Hex("#B98B3F"), UiKit.Hex("#2E7D6B"), UiKit.Hex("#3F7890"), UiKit.Hex("#5E746C") };

            for (int i = 0; i < 4; i++)
            {
                var exhibit = new GameObject("GalleryExhibit_" + i);
                exhibit.transform.SetParent(root.transform, false);
                exhibit.transform.localPosition = new Vector3(xs[i], 0f, 0f);

                CreatePrimitive(exhibit.transform, PrimitiveType.Cube, "展台底座", new Vector3(0f, 0.17f, 0f), Quaternion.identity, new Vector3(3.10f, 0.34f, 2.82f), pedestalMat, false);
                CreatePrimitive(exhibit.transform, PrimitiveType.Cube, "展台台面", new Vector3(0f, 0.38f, 0f), Quaternion.identity, new Vector3(3.24f, 0.08f, 2.96f), stoneMat, false);
                CreatePrimitive(exhibit.transform, PrimitiveType.Cube, "展台金边", new Vector3(0f, 0.365f, -1.50f), Quaternion.identity, new Vector3(2.65f, 0.045f, 0.035f), ringMat, false);
                var pad = CreatePrimitive(exhibit.transform, PrimitiveType.Cube, "展台地灯", new Vector3(0f, -0.014f, 0f), Quaternion.identity, new Vector3(3.36f, 0.026f, 3.10f), ringMat, false);

                var holder = new GameObject("模型_" + titles[i]);
                holder.transform.SetParent(exhibit.transform, false);
                holder.transform.localPosition = new Vector3(0f, 0.43f, 0f);
                holder.transform.localRotation = Quaternion.Euler(0f, i < 2 ? 18f : -12f, 0f);
                holder.transform.localScale = Vector3.one * 0.84f;
                switch (i)
                {
                    case 0: BuildMiniMugong(holder.transform); break;
                    case 1: if (!SpawnGalleryBridge(holder.transform, "WindRain")) BuildMiniWindRain(holder.transform); break;
                    case 2: if (!SpawnGalleryBridge(holder.transform, "StoneArch")) BuildMiniStoneArch(holder.transform); break;
                    default: if (!SpawnGalleryBridge(holder.transform, "FlatBridge")) BuildMiniFlatBridge(holder.transform); break;
                }

                var hot = exhibit.AddComponent<ExhibitHotspot>();
                hot.kind = "typology";
                hot.id = titles[i];
                hot.index = i;
                hot.baseColor = cols[i];
                hot.highlightRenderers = new[] { pad.GetComponent<Renderer>() };
                bundle.galleryHotspots.Add(hot);

                var box = exhibit.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.45f, 0f);
                box.size = new Vector3(3.40f, 2.95f, 2.20f);

                MakeTextCanvas(exhibit.transform, "展签", new Vector3(0f, 3.02f, -0.15f), new Vector2(340f, 126f), 0.0056f, new Color(0.03f, 0.07f, 0.06f, 0.84f),
                    "<b>" + titles[i] + "</b>\n<size=70%>" + subs[i] + "</size>", 26f, UiKit.Cream, false, TextAlignmentOptions.Center, true);

                AddPointLight(exhibit.transform, "展台射灯", new Vector3(0f, 4.35f, -0.7f), new Color(1f, 0.86f, 0.66f), 4.6f, 10f);
            }

            // 长廊建筑框架：梁架、立柱、背景木格栅与宫灯
            CreatePrimitive(root.transform, PrimitiveType.Cube, "长廊顶梁_前", new Vector3(0f, 9.06f, 2.2f), Quaternion.identity, new Vector3(23f, 0.34f, 0.46f), woodDarkMat, false);
            CreatePrimitive(root.transform, PrimitiveType.Cube, "长廊顶梁_后", new Vector3(0f, 9.06f, 5.8f), Quaternion.identity, new Vector3(23f, 0.34f, 0.46f), woodDarkMat, false);
            for (int side = -1; side <= 1; side += 2)
                CreatePrimitive(root.transform, PrimitiveType.Cube, "长廊侧梁_" + side, new Vector3(side * 9.4f, 9.06f, 4.0f), Quaternion.identity, new Vector3(0.36f, 0.34f, 12.5f), woodDarkMat, false);
            SpawnProp(root.transform, "HallColumn", new Vector3(-9.2f, 0f, 1.6f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "HallColumn", new Vector3(-9.2f, 0f, 5.4f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "HallColumn", new Vector3(9.2f, 0f, 1.6f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "HallColumn", new Vector3(9.2f, 0f, 5.4f), Quaternion.identity, 1.0f);
            SpawnProp(root.transform, "LatticePanel", new Vector3(-4.1f, 1.45f, 8.58f), Quaternion.identity, 1.35f);
            SpawnProp(root.transform, "LatticePanel", new Vector3(0f, 1.45f, 8.58f), Quaternion.identity, 1.35f);
            SpawnProp(root.transform, "LatticePanel", new Vector3(4.1f, 1.45f, 8.58f), Quaternion.identity, 1.35f);
            float[] lanternX = { -5.4f, -0.2f, 5.0f };
            for (int i = 0; i < lanternX.Length; i++)
            {
                CreatePrimitive(root.transform, PrimitiveType.Cylinder, "长廊宫灯吊线_" + i, new Vector3(lanternX[i], 8.46f, 5.6f), Quaternion.identity, new Vector3(0.025f, 0.61f, 0.025f), woodDarkMat, false);
                SpawnProp(root.transform, "Lantern", new Vector3(lanternX[i], 7.85f, 5.6f), Quaternion.identity, 1.32f);
            }
            AddPointLight(root.transform, "长廊宫灯光_L", new Vector3(-5.4f, 6.9f, 5.6f), new Color(1f, 0.68f, 0.38f), 2.4f, 8f);
            AddPointLight(root.transform, "长廊宫灯光_R", new Vector3(5.0f, 6.9f, 5.6f), new Color(1f, 0.68f, 0.38f), 2.4f, 8f);
            return root;
        }

        private static void BuildMiniMugong(Transform parent)
        {
            var prefab = LoadHighDetailPrefab();
            if (prefab != null)
            {
                var model = Object.Instantiate(prefab, parent);
                model.name = "木拱廊桥_高精度";
                model.transform.localPosition = new Vector3(0f, 0.027f, 0f);
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 0.095f;
                var plinth = FindDeepChild(model.transform, "mat_plinth_dark");
                if (plinth != null) plinth.gameObject.SetActive(false);
                return;
            }
            // 兜底：若 Prefab 缺失，用程序化小木拱代替
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 prev = Vector3.zero;
                for (int k = 0; k <= 10; k++)
                {
                    float t = k / 10f;
                    float x = Mathf.Lerp(-1.45f, 1.45f, t);
                    float y = 0.12f + 0.72f * (1f - Mathf.Pow(x / 1.45f, 2f));
                    var p = new Vector3(x, y, side * 0.34f);
                    if (k > 0) AddBeamG(parent, "编木拱", prev, p, 0.13f, 0.13f, side > 0 ? woodMat : woodDarkMat);
                    prev = p;
                }
            }
            CreatePrimitive(parent, PrimitiveType.Cube, "桥面", new Vector3(0f, 0.98f, 0f), Quaternion.identity, new Vector3(3.2f, 0.10f, 0.92f), woodLightMat, false);
            for (int k = -2; k <= 2; k++)
            {
                CreatePrimitive(parent, PrimitiveType.Cylinder, "廊柱_L", new Vector3(k * 0.72f, 1.30f, -0.36f), Quaternion.identity, new Vector3(0.07f, 0.27f, 0.07f), woodMat, false);
                CreatePrimitive(parent, PrimitiveType.Cylinder, "廊柱_R", new Vector3(k * 0.72f, 1.30f, 0.36f), Quaternion.identity, new Vector3(0.07f, 0.27f, 0.07f), woodMat, false);
            }
            CreatePrimitive(parent, PrimitiveType.Cube, "屋顶_L", new Vector3(0f, 1.63f, -0.27f), Quaternion.Euler(-24f, 0f, 0f), new Vector3(3.3f, 0.08f, 0.72f), roofMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋顶_R", new Vector3(0f, 1.63f, 0.27f), Quaternion.Euler(24f, 0f, 0f), new Vector3(3.3f, 0.08f, 0.72f), roofMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋脊", new Vector3(0f, 1.80f, 0f), Quaternion.identity, new Vector3(3.35f, 0.07f, 0.10f), woodDarkMat, false);
            CreatePrimitive(parent, PrimitiveType.Sphere, "屋脊宝顶", new Vector3(0f, 1.90f, 0f), Quaternion.identity, Vector3.one * 0.14f, goldMat, false);
        }

        private static Material ResolveGalleryMaterial(Material src)
        {
            string n = src != null ? src.name : "";
            if (n.EndsWith(" (Instance)")) n = n.Substring(0, n.Length - 11);
            if (galleryMatCache.TryGetValue(n, out var cached) && cached != null) return cached;
            Material found = null;
            if (n.StartsWith("M_lq_")) found = Resources.Load<Material>("Materials/Langqiao/" + n);
            if (found == null)
            {
                if (n.Contains("roof") || n.Contains("tile")) found = roofMat;
                else if (n.Contains("stone") || n.Contains("plinth")) found = n.Contains("light") ? stoneLightMat : stoneMat;
                else if (n.Contains("gold") || n.Contains("gilt")) found = goldMat;
                else if (n.Contains("lantern") || n.Contains("glow")) found = propGlowMat;
                else if (n.Contains("cinnabar") || n.Contains("tassel") || n.Contains("red")) found = coralMat;
                else if (n.Contains("wood") || n.Contains("beam") || n.Contains("column")) found = n.Contains("dark") ? woodDarkMat : woodMat;
                else found = woodMat;
                if (src != null) Debug.LogWarning("[BridgeViz] 图鉴桥材质未找到，使用回退：" + n);
            }
            galleryMatCache[n] = found;
            return found;
        }

        private static bool SpawnGalleryBridge(Transform parent, string name)
        {
            if (!galleryBridgesChecked)
            {
                galleryBridgesChecked = true;
                galleryBridgesPrefab = Resources.Load<GameObject>(GalleryBridgesPath);
                if (galleryBridgesPrefab == null)
                    Debug.LogWarning("[BridgeViz] 未找到三桥高精度模型：" + GalleryBridgesPath);
            }
            if (galleryBridgesPrefab == null) return false;
            Transform tpl;
            if (!galleryBridgeTemplates.TryGetValue(name, out tpl) || tpl == null)
            {
                tpl = null;
                foreach (var t in galleryBridgesPrefab.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name) { tpl = t; break; }
                }
                galleryBridgeTemplates[name] = tpl;
                if (tpl == null) Debug.LogWarning("[BridgeViz] 三桥模型中缺少子对象：" + name);
            }
            if (tpl == null) return false;

            var holder = new GameObject(name + "_高精度");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            holder.transform.localScale = Vector3.one;

            var go = Object.Instantiate(tpl.gameObject);
            go.name = name + "_Mesh";
            go.transform.SetParent(holder.transform, false);
            // 保留 FBX 导入自带的轴向校正旋转与缩放
            go.transform.localPosition = tpl.localPosition;
            go.transform.localRotation = tpl.localRotation;
            go.transform.localScale = tpl.localScale;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var srcMats = r.sharedMaterials;
                var dstMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++) dstMats[i] = ResolveGalleryMaterial(srcMats[i]);
                r.sharedMaterials = dstMats;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                if (c != null) Object.Destroy(c);
            return true;
        }

        private static void BuildMiniWindRain(Transform parent)
        {
            CreatePrimitive(parent, PrimitiveType.Cube, "桥台_L", new Vector3(-1.55f, 0.28f, 0f), Quaternion.identity, new Vector3(0.34f, 0.56f, 1.05f), stoneMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "桥台_R", new Vector3(1.55f, 0.28f, 0f), Quaternion.identity, new Vector3(0.34f, 0.56f, 1.05f), stoneMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "桥面", new Vector3(0f, 0.62f, 0f), Quaternion.identity, new Vector3(3.5f, 0.14f, 0.96f), woodLightMat, false);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive(parent, PrimitiveType.Cube, "栏杆_上", new Vector3(0f, 1.02f, side * 0.455f), Quaternion.identity, new Vector3(3.35f, 0.06f, 0.06f), woodDarkMat, false);
                CreatePrimitive(parent, PrimitiveType.Cube, "栏杆_下", new Vector3(0f, 0.85f, side * 0.455f), Quaternion.identity, new Vector3(3.35f, 0.05f, 0.05f), woodDarkMat, false);
            }
            CreatePrimitive(parent, PrimitiveType.Cube, "廊顶_L", new Vector3(0f, 1.46f, -0.28f), Quaternion.Euler(-22f, 0f, 0f), new Vector3(3.25f, 0.08f, 0.70f), roofMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "廊顶_R", new Vector3(0f, 1.46f, 0.28f), Quaternion.Euler(22f, 0f, 0f), new Vector3(3.25f, 0.08f, 0.70f), roofMat, false);

            float[] tx = { -1.02f, 0f, 1.02f };
            float[] top = { 1.50f, 1.86f, 1.50f };
            for (int i = 0; i < 3; i++)
            {
                float x = tx[i], t = top[i];
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        CreatePrimitive(parent, PrimitiveType.Cylinder, "亭柱", new Vector3(x + sx * 0.34f, (0.69f + t) * 0.5f, sz * 0.34f), Quaternion.identity, new Vector3(0.075f, (t - 0.69f) * 0.5f, 0.075f), woodMat, false);
                CreatePrimitive(parent, PrimitiveType.Cube, "亭檐_下", new Vector3(x, t + 0.03f, 0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.96f, 0.09f, 0.96f), roofMat, false);
                CreatePrimitive(parent, PrimitiveType.Cube, "亭檐_上", new Vector3(x, t + 0.31f, 0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.64f, 0.08f, 0.64f), roofMat, false);
                CreatePrimitive(parent, PrimitiveType.Sphere, "亭顶宝珠", new Vector3(x, t + 0.46f, 0f), Quaternion.identity, new Vector3(0.14f, 0.14f, 0.14f), goldMat, false);
                CreatePrimitive(parent, PrimitiveType.Cube, "亭檐_腰线", new Vector3(x, t - 0.04f, 0f), Quaternion.identity, new Vector3(0.88f, 0.045f, 0.88f), goldMat, false);
            }
        }

        private static void BuildMiniStoneArch(Transform parent)
        {
            CreatePrimitive(parent, PrimitiveType.Cube, "石桥台_L", new Vector3(-1.48f, 0.44f, 0f), Quaternion.identity, new Vector3(0.44f, 0.88f, 1.02f), stoneMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "石桥台_R", new Vector3(1.48f, 0.44f, 0f), Quaternion.identity, new Vector3(0.44f, 0.88f, 1.02f), stoneMat, false);
            const int segs = 10;
            float cy = -0.12f, radius = 1.15f;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 0.30f;
                Vector3 prev = Vector3.zero;
                for (int k = 0; k <= segs; k++)
                {
                    float a = Mathf.Lerp(22f, 158f, k / (float)segs) * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius, z);
                    if (k > 0) AddBeamG(parent, "石拱券", prev, p, 0.21f, 0.24f, stoneLightMat);
                    prev = p;
                }
            }
            CreatePrimitive(parent, PrimitiveType.Cube, "拱肩_L", new Vector3(-0.84f, 1.08f, 0f), Quaternion.identity, new Vector3(0.56f, 0.36f, 0.92f), stoneMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "拱肩_R", new Vector3(0.84f, 1.08f, 0f), Quaternion.identity, new Vector3(0.56f, 0.36f, 0.92f), stoneMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "桥面", new Vector3(0f, 1.31f, 0f), Quaternion.identity, new Vector3(3.2f, 0.14f, 1.0f), woodLightMat, false);
            for (int k = -3; k <= 3; k++)
            {
                float x = k * 0.48f;
                CreatePrimitive(parent, PrimitiveType.Cylinder, "廊柱_L", new Vector3(x, 1.66f, -0.36f), Quaternion.identity, new Vector3(0.065f, 0.28f, 0.065f), woodMat, false);
                CreatePrimitive(parent, PrimitiveType.Cylinder, "廊柱_R", new Vector3(x, 1.66f, 0.36f), Quaternion.identity, new Vector3(0.065f, 0.28f, 0.065f), woodMat, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive(parent, PrimitiveType.Cube, "栏杆_上", new Vector3(0f, 1.88f, side * 0.405f), Quaternion.identity, new Vector3(2.95f, 0.055f, 0.055f), woodDarkMat, false);
                CreatePrimitive(parent, PrimitiveType.Cube, "栏杆_下", new Vector3(0f, 1.70f, side * 0.405f), Quaternion.identity, new Vector3(2.95f, 0.05f, 0.05f), woodDarkMat, false);
            }
            CreatePrimitive(parent, PrimitiveType.Cube, "屋顶_L", new Vector3(0f, 2.03f, -0.27f), Quaternion.Euler(-24f, 0f, 0f), new Vector3(3.15f, 0.08f, 0.70f), roofMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋顶_R", new Vector3(0f, 2.03f, 0.27f), Quaternion.Euler(24f, 0f, 0f), new Vector3(3.15f, 0.08f, 0.70f), roofMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋脊", new Vector3(0f, 2.20f, 0f), Quaternion.identity, new Vector3(3.22f, 0.07f, 0.10f), woodDarkMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋脊饰_L", new Vector3(-1.58f, 2.28f, 0f), Quaternion.Euler(0f, 0f, 26f), new Vector3(0.36f, 0.07f, 0.09f), goldMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋脊饰_R", new Vector3(1.58f, 2.28f, 0f), Quaternion.Euler(0f, 0f, -26f), new Vector3(0.36f, 0.07f, 0.09f), goldMat, false);
        }

        private static void BuildMiniFlatBridge(Transform parent)
        {
            float[] px = { -1.28f, 0f, 1.28f };
            foreach (float x in px)
            {
                CreatePrimitive(parent, PrimitiveType.Cube, "石墩", new Vector3(x, 0.46f, 0f), Quaternion.identity, new Vector3(0.34f, 0.92f, 0.96f), stoneMat, false);
                CreatePrimitive(parent, PrimitiveType.Cube, "石墩帽", new Vector3(x, 0.97f, 0f), Quaternion.identity, new Vector3(0.52f, 0.11f, 1.06f), stoneLightMat, false);
            }
            CreatePrimitive(parent, PrimitiveType.Cube, "石梁桥面", new Vector3(0f, 1.08f, 0f), Quaternion.identity, new Vector3(3.5f, 0.15f, 1.0f), woodLightMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "桥面侧板_L", new Vector3(0f, 1.08f, -0.52f), Quaternion.identity, new Vector3(3.52f, 0.18f, 0.06f), woodDarkMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "桥面侧板_R", new Vector3(0f, 1.08f, 0.52f), Quaternion.identity, new Vector3(3.52f, 0.18f, 0.06f), woodDarkMat, false);
            for (int k = -3; k <= 3; k++)
            {
                float x = k * 0.48f;
                CreatePrimitive(parent, PrimitiveType.Cylinder, "廊柱_L", new Vector3(x, 1.55f, -0.37f), Quaternion.identity, new Vector3(0.065f, 0.38f, 0.065f), woodMat, false);
                CreatePrimitive(parent, PrimitiveType.Cylinder, "廊柱_R", new Vector3(x, 1.55f, 0.37f), Quaternion.identity, new Vector3(0.065f, 0.38f, 0.065f), woodMat, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive(parent, PrimitiveType.Cube, "栏杆_上", new Vector3(0f, 1.80f, side * 0.41f), Quaternion.identity, new Vector3(3.05f, 0.055f, 0.055f), woodDarkMat, false);
                CreatePrimitive(parent, PrimitiveType.Cube, "栏杆_下", new Vector3(0f, 1.62f, side * 0.41f), Quaternion.identity, new Vector3(3.05f, 0.05f, 0.05f), woodDarkMat, false);
            }
            CreatePrimitive(parent, PrimitiveType.Cube, "屋顶_L", new Vector3(0f, 1.98f, -0.27f), Quaternion.Euler(-22f, 0f, 0f), new Vector3(3.2f, 0.08f, 0.70f), roofMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋顶_R", new Vector3(0f, 1.98f, 0.27f), Quaternion.Euler(22f, 0f, 0f), new Vector3(3.2f, 0.08f, 0.70f), roofMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋脊", new Vector3(0f, 2.15f, 0f), Quaternion.identity, new Vector3(3.26f, 0.07f, 0.10f), woodDarkMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋脊饰_L", new Vector3(-1.60f, 2.22f, 0f), Quaternion.Euler(0f, 0f, 26f), new Vector3(0.34f, 0.07f, 0.09f), goldMat, false);
            CreatePrimitive(parent, PrimitiveType.Cube, "屋脊饰_R", new Vector3(1.60f, 2.22f, 0f), Quaternion.Euler(0f, 0f, -26f), new Vector3(0.34f, 0.07f, 0.09f), goldMat, false);
        }

        // ---------------------------------------------------------------- 世界空间展签 / 悬浮面板辅助

        private static GameObject MakeTextCanvas(Transform parent, string name, Vector3 pos, Vector2 size, float scale, Color? bg, string text, float fontSize, Color fg, bool serif, TextAlignmentOptions align, bool billboard, float pad = 16f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * scale;
            rt.localPosition = pos;
            rt.localRotation = Quaternion.identity;
            if (bg.HasValue)
            {
                var img = UiKit.Panel(go.transform, "Bg", bg.Value, false);
                UiKit.Stretch(img.gameObject);
            }
            var label = UiKit.Label(go.transform, "Label", text, fontSize, fg, false, serif, align);
            UiKit.Stretch(label.gameObject, pad, pad * 0.45f, pad, pad * 0.45f);
            if (billboard)
            {
                var bb = go.AddComponent<Billboard>();
                bb.cam = Camera.main;
            }
            return go;
        }

        private static void MakeInfoCard(Transform parent, string name, Vector3 pos, string title, string value, string sub, Color accent, float phase)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 240f);
            rt.localScale = Vector3.one * 0.0062f;
            rt.localPosition = pos;
            rt.localRotation = Quaternion.identity;

            var bg = UiKit.Panel(go.transform, "Bg", new Color(0.035f, 0.085f, 0.072f, 0.92f), false);
            UiKit.Stretch(bg.gameObject);
            var bar = UiKit.RawRect(go.transform, "Accent", accent);
            var brt = bar.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.anchoredPosition = new Vector2(22f, 0f);
            brt.sizeDelta = new Vector2(5f, -44f);

            var t = UiKit.Label(go.transform, "Title", title, 23f, UiKit.Muted, true, false, TextAlignmentOptions.TopLeft);
            UiKit.Place(t.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -24f), new Vector2(480f, 34f));
            var v = UiKit.Label(go.transform, "Value", value, 56f, accent, true, false, TextAlignmentOptions.TopLeft);
            UiKit.Place(v.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -64f), new Vector2(480f, 76f));
            var s = UiKit.Label(go.transform, "Sub", sub, 20f, UiKit.Cream, false, false, TextAlignmentOptions.TopLeft);
            UiKit.Place(s.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -152f), new Vector2(490f, 60f));

            var bb = go.AddComponent<Billboard>();
            bb.cam = Camera.main;
            bb.bobAmplitude = 0.10f;
            bb.bobSpeed = 0.75f;
            bb.bobPhase = phase;
        }

        private static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
        }

        private static void AddBeamG(Transform parent, string name, Vector3 a, Vector3 b, float thicknessY, float thicknessZ, Material mat)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            Quaternion rot = Quaternion.FromToRotation(Vector3.right, dir.normalized);
            CreatePrimitive(parent, PrimitiveType.Cube, name, mid, rot, new Vector3(len + 0.03f, thicknessY, thicknessZ), mat, false);
        }

        private static Material ResolvePropMaterial(Material src)
        {
            string n = src != null ? src.name : "";
            if (n.Contains("LanternGlow")) return propGlowMat;
            if (n.Contains("Coral")) return coralMat;
            if (n.Contains("Bamboo")) return bambooMat;
            if (n.Contains("Reed")) return reedMat;
            if (n.Contains("WoodDark")) return woodDarkMat;
            if (n.Contains("WoodLight")) return woodLightMat;
            if (n.Contains("Wood")) return woodMat;
            if (n.Contains("Gold")) return goldMat;
            if (n.Contains("Roof")) return roofMat;
            if (n.Contains("StoneLight")) return stoneLightMat;
            if (n.Contains("Stone")) return stoneMat;
            if (n.Contains("Metal")) return metalMat;
            if (n.Contains("FoliageDark")) return foliageDarkMat;
            if (n.Contains("Foliage")) return foliageMat;
            if (n.Contains("HallWall")) return backdropMat;
            return woodMat;
        }

        private static GameObject SpawnProp(Transform parent, string name, Vector3 pos, Quaternion rot, float scale = 1f)
        {
            if (!scenePropsChecked)
            {
                scenePropsChecked = true;
                scenePropsPrefab = Resources.Load<GameObject>(ScenePropsPath);
                if (scenePropsPrefab == null)
                    Debug.LogWarning("[BridgeViz] 未找到场景道具模型：" + ScenePropsPath);
            }
            if (scenePropsPrefab == null) return null;
            Transform tpl;
            if (!propTemplates.TryGetValue(name, out tpl) || tpl == null)
            {
                tpl = null;
                foreach (var t in scenePropsPrefab.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name) { tpl = t; break; }
                }
                propTemplates[name] = tpl;
                if (tpl == null) Debug.LogWarning("[BridgeViz] 场景道具缺少子对象：" + name);
            }
            if (tpl == null) return null;
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = pos;
            holder.transform.localRotation = rot;
            holder.transform.localScale = Vector3.one * scale;
            var go = Object.Instantiate(tpl.gameObject);
            go.name = name + "_Mesh";
            go.transform.SetParent(holder.transform, false);
            // 保留 FBX 导入时自带的 270° 轴向校正旋转与缩放，不能覆盖成单位变换
            go.transform.localPosition = tpl.localPosition;
            go.transform.localRotation = tpl.localRotation;
            go.transform.localScale = tpl.localScale;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var srcMats = r.sharedMaterials;
                var dstMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++) dstMats[i] = ResolvePropMaterial(srcMats[i]);
                r.sharedMaterials = dstMats;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                if (c != null) Object.Destroy(c);
            return holder;
        }

        private static GameObject LoadHighDetailPrefab()
        {
            if (!highDetailChecked)
            {
                highDetailChecked = true;
                highDetailPrefab = Resources.Load<GameObject>(HighDetailPrefabPath);
                if (highDetailPrefab == null)
                    Debug.LogWarning("[BridgeViz] 未找到高精度模型 Prefab，回退到程序化占位模型：" + HighDetailPrefabPath);
            }
            return highDetailPrefab;
        }

        private static BridgeInstance BuildBridge(Transform parent, Vector3 origin, float placeholderScale, float detailScale, bool hidePlinth)
        {
            var prefab = LoadHighDetailPrefab();
            if (prefab != null) return BuildDetailBridge(parent, origin, detailScale, prefab, hidePlinth);
            return BuildPlaceholderBridge(parent, origin, placeholderScale);
        }

        private static BridgeInstance BuildDetailBridge(Transform parent, Vector3 origin, float scale, GameObject prefab, bool hidePlinth)
        {
            var inst = new BridgeInstance();
            var root = new GameObject("廊桥模型");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = origin;
            root.transform.localScale = Vector3.one * scale;
            inst.root = root;

            var model = Object.Instantiate(prefab, root.transform);
            model.name = "LangqiaoHighDetail";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            foreach (var def in DetailPartDefs)
            {
                Transform partTransform = null;
                foreach (Transform child in model.transform)
                {
                    if (child.name == def.id) { partTransform = child; break; }
                }
                if (partTransform == null)
                {
                    Debug.LogError("[BridgeViz] 高精度模型缺少部件节点：" + def.id);
                    continue;
                }
                var part = partTransform.GetComponent<BridgePart>();
                if (part == null) part = partTransform.gameObject.AddComponent<BridgePart>();
                part.partId = def.id;
                part.displayName = def.displayName;
                part.materialName = def.materialName;
                part.functionText = def.functionText;
                part.description = def.description;
                part.explodeOffset = def.explodeOffset;
                part.baseColor = UiKit.Hex(def.baseHex);
                part.preserveMaterialColors = true;
                inst.parts.Add(part);
            }

            if (hidePlinth)
            {
                Transform plinth = FindDeepChild(model.transform, "mat_plinth_dark");
                if (plinth != null) plinth.gameObject.SetActive(false);
            }

            var explode = root.AddComponent<ExplodeController>();
            explode.Init(inst.parts);
            inst.explode = explode;
            return inst;
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                var found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static BridgeInstance BuildPlaceholderBridge(Transform parent, Vector3 origin, float scale)
        {
            var inst = new BridgeInstance();
            var root = new GameObject("廊桥模型");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = origin;
            root.transform.localScale = Vector3.one * scale;
            inst.root = root;

            var foundation = NewPart(root.transform, inst.parts, "foundation", "01 桥台与基础", "石材 / 块石", "把桥面与木拱荷载传到两岸地基。", "桥台与基础是廊桥的承重起点，块石砌筑抵御水流冲刷。", new Vector3(0f, -0.35f, 0f), UiKit.Hex("#6B726C"));
            CreatePrimitive(foundation.transform, PrimitiveType.Cube, "左桥台", new Vector3(-5.75f, 0.55f, 0f), Quaternion.identity, new Vector3(1.35f, 1.25f, 3.5f), stoneMat);
            CreatePrimitive(foundation.transform, PrimitiveType.Cube, "右桥台", new Vector3(5.75f, 0.55f, 0f), Quaternion.identity, new Vector3(1.35f, 1.25f, 3.5f), stoneMat);
            CreatePrimitive(foundation.transform, PrimitiveType.Cube, "左台阶", new Vector3(-6.8f, 0.2f, 0f), Quaternion.identity, new Vector3(1.1f, 0.4f, 2.4f), stoneMat);

            var archLower = NewPart(root.transform, inst.parts, "arch_lower", "02 下拱 · 三节苗", "杉木 / 拱骨", "作为编木拱的第一层拱骨，承受桥面传来的竖向荷载。", "三节苗由短木与长木相接，是编木拱系统的基础层。", new Vector3(0f, -0.8f, 0f), UiKit.Hex("#6E4326"));
            AddArch(archLower.transform, "下拱", 0.32f, 1.42f, 1.05f, 6, 0.17f, woodDarkMat);

            var archUpper = NewPart(root.transform, inst.parts, "arch_upper", "03 上拱 · 五节苗", "杉木 / 拱骨", "与下拱交错穿插，形成互承体系，把集中荷载分散到拱架。", "五节苗与三节苗上下交织，节点相互挤压，使木拱成为整体。", new Vector3(0f, -0.3f, 0f), UiKit.Hex("#9A6238"));
            AddArch(archUpper.transform, "上拱", 0.58f, 1.40f, 0.78f, 8, 0.16f, woodMat);

            var beams = NewPart(root.transform, inst.parts, "beams", "04 横梁与穿插木", "杉木 / 横木", "连接两侧拱架与立柱，保证横向稳定。", "横梁将两侧拱架连成整体，并把桥面荷载分配给拱骨。", new Vector3(0f, 0.15f, 0f), UiKit.Hex("#6E4326"));
            float[] beamXs = { -3.6f, -1.8f, 0f, 1.8f, 3.6f };
            foreach (float x in beamXs)
                CreatePrimitive(beams.transform, PrimitiveType.Cylinder, "横梁", new Vector3(x, 2.0f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.13f, 1.35f, 0.13f), woodDarkMat);

            var deck = NewPart(root.transform, inst.parts, "deck", "05 桥面与桥板", "木板 / 桥面", "形成人行通道，并把荷载传给横梁与拱骨。", "桥面板铺设在横梁之上，是行人直接接触的界面。", new Vector3(0f, 0.55f, 0f), UiKit.Hex("#C08A55"));
            CreatePrimitive(deck.transform, PrimitiveType.Cube, "桥面", new Vector3(0f, 2.25f, 0f), Quaternion.identity, new Vector3(10.8f, 0.16f, 2.9f), woodLightMat);

            var columns = NewPart(root.transform, inst.parts, "columns", "06 廊屋立柱", "杉木 / 立柱", "支撑屋顶、形成廊屋空间，同时保护桥面与木拱免受雨水侵蚀。", "廊屋立柱把屋顶荷载传至桥面与拱架，形成“桥上有屋”的形制。", new Vector3(0f, 0.85f, 0f), UiKit.Hex("#9A6238"));
            for (int i = 0; i < 6; i++)
            {
                float x = -4.5f + i * 1.8f;
                CreatePrimitive(columns.transform, PrimitiveType.Cylinder, "立柱_L", new Vector3(x, 3.05f, -1.15f), Quaternion.identity, new Vector3(0.15f, 0.74f, 0.15f), woodMat);
                CreatePrimitive(columns.transform, PrimitiveType.Cylinder, "立柱_R", new Vector3(x, 3.05f, 1.15f), Quaternion.identity, new Vector3(0.15f, 0.74f, 0.15f), woodMat);
            }

            var roof = NewPart(root.transform, inst.parts, "roof", "07 屋顶", "青瓦 / 木构", "遮风避雨，延长木构寿命，也是廊桥最具识别度的外观轮廓。", "屋面覆盖在廊屋之上，保护木构主体免受日晒雨淋。", new Vector3(0f, 1.35f, 0f), UiKit.Hex("#2B3B3A"));
            CreatePrimitive(roof.transform, PrimitiveType.Cube, "屋面_左", new Vector3(0f, 4.02f, -0.66f), Quaternion.Euler(-24f, 0f, 0f), new Vector3(11.5f, 0.13f, 1.42f), roofMat);
            CreatePrimitive(roof.transform, PrimitiveType.Cube, "屋面_右", new Vector3(0f, 4.02f, 0.66f), Quaternion.Euler(24f, 0f, 0f), new Vector3(11.5f, 0.13f, 1.42f), roofMat);
            CreatePrimitive(roof.transform, PrimitiveType.Cube, "屋脊", new Vector3(0f, 4.36f, 0f), Quaternion.identity, new Vector3(11.9f, 0.17f, 0.20f), woodDarkMat);
            CreatePrimitive(roof.transform, PrimitiveType.Cube, "屋脊装饰_L", new Vector3(-5.95f, 4.51f, 0f), Quaternion.Euler(0f, 0f, 28f), new Vector3(0.6f, 0.14f, 0.2f), goldMat);
            CreatePrimitive(roof.transform, PrimitiveType.Cube, "屋脊装饰_R", new Vector3(5.95f, 4.51f, 0f), Quaternion.Euler(0f, 0f, -28f), new Vector3(0.6f, 0.14f, 0.2f), goldMat);

            var railing = NewPart(root.transform, inst.parts, "railing", "08 栏杆与护栏", "杉木 / 栏杆", "保障行人安全，同时界定廊屋内部空间。", "栏杆与立柱共同构成廊屋的边界，也强化了廊桥的线性轮廓。", new Vector3(0f, 0.65f, 0f), UiKit.Hex("#6E4326"));
            CreatePrimitive(railing.transform, PrimitiveType.Cube, "上栏杆_L", new Vector3(0f, 3.28f, -1.32f), Quaternion.identity, new Vector3(10.7f, 0.07f, 0.08f), woodDarkMat);
            CreatePrimitive(railing.transform, PrimitiveType.Cube, "上栏杆_R", new Vector3(0f, 3.28f, 1.32f), Quaternion.identity, new Vector3(10.7f, 0.07f, 0.08f), woodDarkMat);
            CreatePrimitive(railing.transform, PrimitiveType.Cube, "下栏杆_L", new Vector3(0f, 2.68f, -1.32f), Quaternion.identity, new Vector3(10.7f, 0.06f, 0.07f), woodDarkMat);
            CreatePrimitive(railing.transform, PrimitiveType.Cube, "下栏杆_R", new Vector3(0f, 2.68f, 1.32f), Quaternion.identity, new Vector3(10.7f, 0.06f, 0.07f), woodDarkMat);

            var explode = root.AddComponent<ExplodeController>();
            explode.Init(inst.parts);
            inst.explode = explode;
            return inst;
        }

        private static BridgePart NewPart(Transform parent, List<BridgePart> list, string id, string displayName, string materialName, string functionText, string description, Vector3 explodeOffset, Color baseColor)
        {
            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            var part = go.AddComponent<BridgePart>();
            part.partId = id;
            part.displayName = displayName;
            part.materialName = materialName;
            part.functionText = functionText;
            part.description = description;
            part.explodeOffset = explodeOffset;
            part.baseColor = baseColor;
            list.Add(part);
            return part;
        }

        private static void AddArch(Transform parent, string label, float yBase, float curve, float z, int segments, float thickness, Material mat)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float zz = z * side;
                Vector3 prev = Vector3.zero;
                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    float x = Mathf.Lerp(-5.25f, 5.25f, t);
                    float y = yBase + curve * (1f - Mathf.Pow((x / 5.25f), 2f));
                    Vector3 p = new Vector3(x, y, zz);
                    if (i > 0) AddBeam(parent, label, prev, p, thickness, thickness, mat);
                    prev = p;
                }
            }
        }

        private static void AddBeam(Transform parent, string name, Vector3 a, Vector3 b, float thicknessY, float thicknessZ, Material mat)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            Quaternion rot = Quaternion.FromToRotation(Vector3.right, dir.normalized);
            CreatePrimitive(parent, PrimitiveType.Cube, name, mid, rot, new Vector3(len + 0.04f, thicknessY, thicknessZ), mat);
        }
    }
}