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