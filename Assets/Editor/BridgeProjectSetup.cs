using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace BridgeViz.EditorTools
{
    public static class BridgeProjectSetup
    {
        [MenuItem("Bridge/Setup Project (Fonts + Scene)")]
        public static void Setup()
        {
            CreateFonts();
            CreateMaterials();
            ConfigurePlayer();
            CreateMainScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BridgeViz] Project setup complete.");
        }

        private static void CreateMaterials()
        {
            string dir = "Assets/Resources/Materials";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/BridgeVizLit.shader");
            if (shader == null) shader = Shader.Find("BridgeViz/StylizedLit");
            if (shader == null)
            {
                Debug.LogError("[BridgeViz] BridgeViz/StylizedLit shader not found.");
                return;
            }
            CreateMaterial(shader, dir, "M_Wood", "#9A6238", 0.28f, 0f, null);
            CreateMaterial(shader, dir, "M_WoodDark", "#6E4326", 0.24f, 0f, null);
            CreateMaterial(shader, dir, "M_WoodLight", "#C08A55", 0.30f, 0f, null);
            CreateMaterial(shader, dir, "M_Stone", "#7B827C", 0.22f, 0f, null);
            CreateMaterial(shader, dir, "M_Roof", "#2B3B3A", 0.36f, 0f, null);
            CreateMaterial(shader, dir, "M_Gold", "#D8B25A", 0.45f, 0.2f, "#6A5626");
            CreateMaterial(shader, dir, "M_Water", "#18494A", 0.92f, 0.05f, null);
            CreateMaterial(shader, dir, "M_Bank", "#2D4A3B", 0.18f, 0f, null);
            CreateMaterial(shader, dir, "M_Hill", "#1E3B34", 0.12f, 0f, null);
            CreateMaterial(shader, dir, "M_LabFloor", "#101C19", 0.62f, 0f, null);
            CreateMaterial(shader, dir, "M_Pedestal", "#22342E", 0.42f, 0f, null);
            CreateMaterial(shader, dir, "M_Backdrop", "#15251F", 0.12f, 0f, null);
            CreateMaterial(shader, dir, "M_Bench", "#3A2A1C", 0.24f, 0f, null);

            // 动态溪水材质：BridgeViz/Water 着色器（流动波纹 + 顺流亮带 + 波峰泡沫）
            var waterShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/BridgeVizWater.shader");
            if (waterShader == null) waterShader = Shader.Find("BridgeViz/Water");
            if (waterShader != null)
            {
                string wpath = dir + "/M_WaterFlow.mat";
                var wm = AssetDatabase.LoadAssetAtPath<Material>(wpath);
                if (wm == null)
                {
                    wm = new Material(waterShader);
                    AssetDatabase.CreateAsset(wm, wpath);
                }
                wm.shader = waterShader;
                Color c1, c2, c3;
                ColorUtility.TryParseHtmlString("#1E6462", out c1);
                ColorUtility.TryParseHtmlString("#0B3238", out c2);
                ColorUtility.TryParseHtmlString("#A6E3D6", out c3);
                if (wm.HasProperty("_ShallowColor")) wm.SetColor("_ShallowColor", c1);
                if (wm.HasProperty("_DeepColor")) wm.SetColor("_DeepColor", c2);
                if (wm.HasProperty("_FoamColor")) wm.SetColor("_FoamColor", c3);
                if (wm.HasProperty("_FlowDir")) wm.SetVector("_FlowDir", new Vector4(0.18f, 0f, 1f, 0f));
                if (wm.HasProperty("_FlowSpeed")) wm.SetFloat("_FlowSpeed", 1.0f);
                if (wm.HasProperty("_RippleScale")) wm.SetFloat("_RippleScale", 1.35f);
                if (wm.HasProperty("_WaveStrength")) wm.SetFloat("_WaveStrength", 0.78f);
                if (wm.HasProperty("_FoamAmount")) wm.SetFloat("_FoamAmount", 0.46f);
                EditorUtility.SetDirty(wm);
            }
            else
            {
                Debug.LogWarning("[BridgeViz] BridgeViz/Water shader not found, fallback to static water.");
            }

            // 山水首页自然地形与植被材质（与 LandscapeSet.fbx 内材质名一一对应）
            string[,] extraMats = new string[,]
            {
                {"M_Grass","#3A6742","0.12","0",""}, {"M_GrassB","#417146","0.12","0",""}, {"M_GrassC","#4F8350","0.14","0",""},
                {"M_GrassD","#2B5439","0.11","0",""}, {"M_Moss","#567849","0.12","0",""}, {"M_HillGrass","#2A5340","0.10","0",""},
                {"M_Dirt","#665741","0.10","0",""}, {"M_PathStone","#85806F","0.26","0",""}, {"M_PathStoneB","#6E6B5E","0.22","0",""},
                {"M_StoneDark","#454F49","0.22","0",""}, {"M_MossStone","#5F7A50","0.16","0",""}, {"M_Rock","#6E7570","0.22","0",""},
                {"M_RockDark","#4C5852","0.18","0",""}, {"M_HillNear","#1E463C","0.08","0",""}, {"M_HillMid","#173B36","0.06","0",""},
                {"M_HillFar","#102E2E","0.04","0",""},
                {"M_Trunk","#4A3625","0.16","0",""}, {"M_TrunkMoss","#575A3E","0.14","0",""},
                {"M_Leaf","#3F7B4A","0.16","0",""}, {"M_LeafLight","#5D9655","0.18","0",""}, {"M_LeafDark","#2B5B3F","0.14","0",""},
                {"M_Pine","#2B5B49","0.14","0",""}, {"M_PineLight","#437859","0.16","0",""}, {"M_PineDark","#1F463A","0.12","0",""},
                {"M_Willow","#7BA659","0.16","0",""}, {"M_WillowLight","#9DBF70","0.18","0",""},
                {"M_Shrub","#366B46","0.14","0",""}, {"M_ShrubLight","#548A50","0.16","0",""},
                {"M_GrassBlade","#4E874D","0.14","0",""}, {"M_GrassBladeLight","#71A458","0.16","0",""}, {"M_GrassBladeDark","#326444","0.12","0",""},
                {"M_FlowerStem","#487644","0.14","0",""}, {"M_FlowerWhite","#EDE5CF","0.32","0","#2E2C26"},
                {"M_FlowerYellow","#E8BC4B","0.30","0","#3E3113"}, {"M_FlowerPink","#E89BAF","0.30","0","#38232A"},
                {"M_FlowerPurple","#AD87D4","0.30","0","#2B2136"}, {"M_FlowerCenter","#E9A93A","0.34","0","#43300F"},
                {"M_ReedGreen","#7C9E50","0.16","0",""}, {"M_ReedGold","#B8904B","0.22","0",""},
                {"M_Lily","#3A7749","0.42","0",""}, {"M_LilyLight","#5E9B58","0.44","0",""},
                {"M_LilyFlower","#F7BCCD","0.38","0","#40303A"}, {"M_LilyCenter","#F4C852","0.38","0","#4C3A14"},
            };
            for (int i = 0; i < extraMats.GetLength(0); i++)
            {
                CreateMaterial(shader, dir, extraMats[i, 0], extraMats[i, 1], float.Parse(extraMats[i, 2], System.Globalization.CultureInfo.InvariantCulture), 0f, extraMats[i, 4] == "" ? null : extraMats[i, 4]);
            }
        }

        private static void CreateMaterial(Shader shader, string dir, string name, string hex, float smoothness, float metallic, string emissionHex)
        {
            string path = dir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                Color e = Color.black;
                if (!string.IsNullOrEmpty(emissionHex)) ColorUtility.TryParseHtmlString(emissionHex, out e);
                mat.SetColor("_EmissionColor", e);
            }
            EditorUtility.SetDirty(mat);
        }

        private static void CreateFonts()
        {
            CreateFont("NotoSansSC-Regular", "Assets/Resources/Fonts/NotoSansSC-Regular.otf", 64, 2048);
            CreateFont("NotoSansSC-Bold", "Assets/Resources/Fonts/NotoSansSC-Bold.otf", 64, 2048);
            CreateFont("SourceHanSerifSC-SemiBold", "Assets/Resources/Fonts/SourceHanSerifSC-SemiBold.otf", 72, 2048);
            CreateFont("SourceHanSerifSC-Regular", "Assets/Resources/Fonts/SourceHanSerifSC-Regular.otf", 64, 2048);
        }

        private static void CreateFont(string name, string fontPath, int samplingSize, int atlasSize)
        {
            string assetPath = "Assets/Resources/Fonts/" + name + ".asset";
            if (File.Exists(assetPath)) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogWarning("[BridgeViz] Font not found: " + fontPath);
                return;
            }

            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, samplingSize, 6, GlyphRenderMode.SDFAA, atlasSize, atlasSize, AtlasPopulationMode.Dynamic, true);
            if (fa == null)
            {
                Debug.LogWarning("[BridgeViz] Failed to create TMP font asset: " + name);
                return;
            }
            fa.name = name;
            AssetDatabase.CreateAsset(fa, assetPath);
            if (fa.material != null && !AssetDatabase.Contains(fa.material)) AssetDatabase.AddObjectToAsset(fa.material, fa);
            if (fa.atlasTexture != null && !AssetDatabase.Contains(fa.atlasTexture)) AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
            EditorUtility.SetDirty(fa);
            Debug.Log("[BridgeViz] TMP font created: " + assetPath);
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "山东女子学院 人工智能学院";
            PlayerSettings.productName = "廊桥文化遗产可视化";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        private static void CreateMainScene()
        {
            string scenePath = "Assets/Scenes/Main.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("BridgeApp");
            go.AddComponent<BridgeApp>();
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            Debug.Log("[BridgeViz] Main scene saved: " + scenePath);
        }

        [MenuItem("Bridge/Setup And Build Windows")]
        public static void SetupAndBuild()
        {
            Setup();
            BuildWindows();
        }

        [MenuItem("Bridge/Build Windows Player")]
        public static void BuildWindows()
        {
            string outputDir = "Build/Windows";
            if (!Directory.Exists(outputDir)) Directory.CreateDirectory(outputDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = outputDir + "/BridgeViz.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[BridgeViz] Build result: " + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}