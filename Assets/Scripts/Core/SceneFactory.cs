using System.Collections.Generic;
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
        public BridgeInstance labBridge;
        public BridgeInstance workshopBridge;
    }

    public static class SceneFactory
    {
        private static Material woodMat, woodDarkMat, woodLightMat, stoneMat, roofMat, goldMat, ringMat, waterMat, bankMat, hillMat, floorMat, pedestalMat, backdropMat, benchMat;

        private const string HighDetailPrefabPath = "Models/LangqiaoHighDetail";
        private static GameObject highDetailPrefab;
        private static bool highDetailChecked;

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
            return bundle;
        }

        private static void SetupMaterials()
        {
            woodMat = MakeLit("M_Wood", UiKit.Hex("#9A6238"), 0.28f);
            woodDarkMat = MakeLit("M_WoodDark", UiKit.Hex("#6E4326"), 0.24f);
            woodLightMat = MakeLit("M_WoodLight", UiKit.Hex("#C08A55"), 0.30f);
            stoneMat = MakeLit("M_Stone", UiKit.Hex("#7B827C"), 0.22f);
            roofMat = MakeLit("M_Roof", UiKit.Hex("#2B3B3A"), 0.36f);
            goldMat = MakeLit("M_Gold", UiKit.Hex("#D8B25A"), 0.45f, 0.2f, UiKit.Hex("#D8B25A") * 0.75f);
            ringMat = MakeLit("M_Gold", UiKit.Hex("#8C7A45"), 0.45f, 0.2f, UiKit.Hex("#D8B25A") * 0.16f);
            waterMat = MakeLit("M_Water", UiKit.Hex("#143F42"), 0.92f, 0.05f);
            bankMat = MakeLit("M_Bank", UiKit.Hex("#29483A"), 0.18f);
            hillMat = MakeLit("M_Hill", UiKit.Hex("#152E2A"), 0.12f);
            floorMat = MakeLit("M_LabFloor", UiKit.Hex("#101C19"), 0.62f);
            pedestalMat = MakeLit("M_Pedestal", UiKit.Hex("#22342E"), 0.42f);
            backdropMat = MakeLit("M_Backdrop", UiKit.Hex("#15251F"), 0.12f);
            benchMat = MakeLit("M_Bench", UiKit.Hex("#3A2A1C"), 0.24f);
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
            // Bridge（景观模式隐藏展示底座，让桥台自然落在两岸之间）
            BuildBridge(root.transform, new Vector3(0f, -0.03f, 0f), 1f, 0.42f, true);
            return root;
        }

        private static GameObject BuildLab(WorldBundle bundle, out BridgeInstance bridge)
        {
            var root = new GameObject("LabRoot");
            CreatePrimitive(root.transform, PrimitiveType.Plane, "展厅地面", new Vector3(0f, -0.03f, 0f), Quaternion.identity, new Vector3(5f, 1f, 5f), floorMat, false);
            // 仅保留地面与背景墙，避免大面积圆形展台在透视下像一块阴影
            CreatePrimitive(root.transform, PrimitiveType.Cube, "背景墙", new Vector3(0f, 7f, 11f), Quaternion.identity, new Vector3(38f, 16f, 0.3f), backdropMat, false);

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

            var fill = new GameObject("WorkshopLight");
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(-2f, 6f, -5f);
            var l = fill.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.78f, 0.52f); l.intensity = 8f; l.range = 22f;

            bridge = BuildBridge(root.transform, new Vector3(0f, 0.06f, 0f), 0.88f, 0.34f, false);
            return root;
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