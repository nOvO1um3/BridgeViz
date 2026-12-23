using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BridgeViz
{
    public partial class BridgeApp : MonoBehaviour
    {
        private WorldBundle world;
        private Canvas canvas;
        private RectTransform pagesRoot;
        private readonly Dictionary<string, GameObject> pages = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> labPartButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, BridgePart> labPartMap = new Dictionary<string, BridgePart>();

        // 每个主模块内的子页面（3 个/模块）
        private readonly Dictionary<string, Dictionary<string, GameObject>> subPages = new Dictionary<string, Dictionary<string, GameObject>>();
        private readonly Dictionary<string, Dictionary<string, Button>> subTabButtons = new Dictionary<string, Dictionary<string, Button>>();
        private readonly Dictionary<string, RectTransform> subTabBars = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, string[]> subTabOrder = new Dictionary<string, string[]>();
        private readonly Dictionary<string, string> subTabDefault = new Dictionary<string, string>();

        private string currentPage = "home";
        private string currentMode = "landscape";
        private string selectedLabPartId = "arch_lower";
        private BridgePart hoveredPart;
        private BridgePart selectedPart;
        private MaterialPropertyBlock mpb;
        private WorkshopChallenge workshop;

        private TMP_Text mapDetailText;
        private TMP_Text labInfoTitle;
        private TMP_Text labInfoBody;
        private Button explodeButton;
        private TMP_Text autoRotateLabel;

        private readonly List<Button> archiveButtons = new List<Button>();
        private readonly List<BridgeRecord> archiveList = new List<BridgeRecord>();
        private int selectedArchiveIndex;
        private TMP_Text archiveName, archiveMeta, archiveDesc, archiveSource;
        private TMP_Text archiveLen, archiveSpan, archiveYear;

        // 图鉴桥型详情
        private readonly List<Image> typologyCards = new List<Image>();
        private TMP_Text typoDetailTag, typoDetailTitle, typoDetailBody, typoDetailMeta;
        private int selectedTypologyIndex;

        // 双桥对比
        private int compareIndexA;
        private int compareIndexB = 1;
        private TMP_Text cmpNameA, cmpMetaA, cmpNameB, cmpMetaB;
        private readonly TMP_Text[] cmpValueA = new TMP_Text[7];
        private readonly TMP_Text[] cmpValueB = new TMP_Text[7];

        // 营造工坊
        private TMP_Text workshopStepTitle, workshopHint, workshopProgress, workshopFeedback;
        private TMP_Text workshopTimerText, workshopRecordText;
        private Button workshopRestartButton;
        private GameObject workshopOptionsPanel;
        private readonly Dictionary<string, Button> workshopOptionButtons = new Dictionary<string, Button>();
        private float workshopStartTime;
        private float workshopRunTime;
        private bool workshopRunning;

        // 三维展厅 / 图鉴长廊
        private readonly List<ExhibitHotspot> dataHallHotspots = new List<ExhibitHotspot>();
        private readonly List<ExhibitHotspot> galleryHotspots = new List<ExhibitHotspot>();
        private ExhibitHotspot hoveredHotspot;
        private readonly Dictionary<string, string> activeSubpage = new Dictionary<string, string>();
        private string selectedProvinceName = "福建";
        private TMP_Text hallProvinceTitle, hallProvinceBody, hallProvinceHint;
        private TMP_Text hallTypoTag, hallTypoTitle, hallTypoBody, hallTypoMeta;
        private TMP_Text hallAutoLabel, galleryAutoLabel;
        private bool duskMode;
        private TMP_Text duskLabel;

        private static readonly (string title, string tag, string desc, string rep, string core, string dist)[] TypologyData =
        {
            ("木拱廊桥", "闽浙山区代表", "用短木与长木交错编成拱架，桥上建廊屋遮风避雨，是浙南、闽东北最具辨识度的廊桥形制。", "代表：万安桥、北涧桥、溪东桥", "核心结构：三节苗 + 五节苗编木拱，节点相互挤压形成整体受力。", "主要分布：浙江南部、福建东北部山区溪流与古道要冲。"),
            ("风雨桥", "侗族公共空间", "桥、廊、亭、塔结合，既是跨溪通道，也是村寨集会、休憩与仪式的公共空间。", "代表：程阳永济桥、地坪风雨桥", "核心结构：木梁桥面 + 廊屋 + 桥亭，部分桥头设鼓楼式亭阁。", "主要分布：广西、贵州、湖南侗族聚居的溪河与村寨入口。"),
            ("石拱廊桥", "石构 + 廊屋", "以石拱为承重主体，上覆木构廊屋，常见于山地溪流与古道要冲。", "代表：正式版将补充代表桥与结构拆解", "核心结构：石拱券承重，廊屋多为木构，桥面铺石或木板。", "主要分布：江南、浙闽山区及古道沿线，现存实例需逐一核验。"),
            ("平廊桥", "梁桥 + 廊屋", "以石梁或木梁为桥面承重，廊屋覆盖其上，结构简洁，分布广泛。", "代表：正式版将补充样本与对比", "核心结构：石梁或木梁作桥面承重，上建立柱与屋顶。", "主要分布：南方多雨山区与村落，强调遮风避雨与通行功能。")
        };

        private void Start()
        {
            UiKit.EnsureEventSystem();
            world = SceneFactory.CreateWorld();
            mpb = new MaterialPropertyBlock();

            if (world.labBridge != null)
            {
                foreach (var p in world.labBridge.parts) labPartMap[p.partId] = p;
            }

            workshop = world.workshopRoot.AddComponent<WorkshopChallenge>();
            workshop.Setup(world.workshopBridge.parts.ToArray());

            if (world.dataHallHotspots != null) dataHallHotspots.AddRange(world.dataHallHotspots);
            if (world.galleryHotspots != null) galleryHotspots.AddRange(world.galleryHotspots);

            BuildUI();
            ShowPage("home");
        }

        // ---------------------------------------------------------------- 子页面与导航

        private void AddSubTabs(GameObject page, string module, string[] ids, string[] labels)
        {
            subTabOrder[module] = ids;
            subTabDefault[module] = ids[0];
            if (!subTabButtons.ContainsKey(module)) subTabButtons[module] = new Dictionary<string, Button>();

            int n = ids.Length;
            float w = 146f, gap = 8f;
            float total = n * w + (n - 1) * gap;
            var bar = UiKit.Panel(page.transform, "SubTabs_" + module, new Color(0.035f, 0.075f, 0.063f, 0.93f), false);
            TopRight(bar.gameObject, 48f, 30f, total + 16f, 48f);
            subTabBars[module] = bar.rectTransform;

            for (int i = 0; i < n; i++)
            {
                string id = ids[i];
                var btn = UiKit.Button(bar.transform, "Tab_" + id, labels[i], new Color(0f, 0f, 0f, 0f), UiKit.Muted, () => ShowSubpage(module, id), 16f, true);
                TopLeft(btn.gameObject, 8f + i * (w + gap), 7f, w, 34f);
                subTabButtons[module][id] = btn;
            }
        }

        private GameObject CreateSubPage(GameObject page, string module, string id)
        {
            var go = new GameObject("Sub_" + id, typeof(RectTransform));
            go.transform.SetParent(page.transform, false);
            UiKit.Stretch(go);
            if (!subPages.ContainsKey(module)) subPages[module] = new Dictionary<string, GameObject>();
            subPages[module][id] = go;
            go.SetActive(false);
            return go;
        }

        private void ShowSubpage(string module, string id)
        {
            if (!subPages.ContainsKey(module) || !subPages[module].ContainsKey(id)) return;
            activeSubpage[module] = id;
            foreach (var kv in subPages[module]) kv.Value.SetActive(kv.Key == id);
            if (subTabBars.ContainsKey(module) && subTabBars[module] != null) subTabBars[module].SetAsLastSibling();

            // 三维展厅 / 长廊需要露出 3D 场景，其余子页保留深色页面底
            if (pages.ContainsKey(module))
            {
                var dim = pages[module].transform.Find("PageDim");
                if (dim != null)
                {
                    bool hall = (module == "map" && id == "map_hall") || (module == "typology" && id == "typo_hall");
                    dim.gameObject.SetActive(!hall);
                }
            }

            if (subTabButtons.ContainsKey(module))
            {
                foreach (var kv in subTabButtons[module])
                {
                    var img = kv.Value.targetGraphic as Image;
                    if (img != null) img.color = kv.Key == id ? new Color(0.18f, 0.42f, 0.37f, 0.98f) : new Color(0f, 0f, 0f, 0f);
                    var txt = kv.Value.GetComponentInChildren<TMP_Text>();
                    if (txt != null) txt.color = kv.Key == id ? UiKit.Cream : UiKit.Muted;
                }
            }

            if (module == currentPage) ApplyModeForView();

            if (module == "map" && id == "map_hall")
            {
                RefreshHallProvinceUI();
                RefreshExhibitHighlights();
            }
            if (module == "archive" && id == "archive_compare") RefreshCompareView();
            if (module == "workshop" && id == "workshop_record") RefreshWorkshopRecord();
            if (module == "typology" && (id == "typo_types" || id == "typo_hall")) SelectTypologyType(selectedTypologyIndex);
        }

        // ---------------------------------------------------------------- UI construction

        private void BuildUI()
        {
            canvas = UiKit.CreateCanvas("MainCanvas");
            var root = canvas.transform;

            // Top bar
            var top = UiKit.Panel(root, "TopBar", new Color(0.035f, 0.075f, 0.063f, 0.93f), true);
            var topRt = top.rectTransform;
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.offsetMin = new Vector2(0f, -86f);
            topRt.offsetMax = Vector2.zero;

            var brand = UiKit.Label(top.transform, "Brand", "廊桥", 36f, UiKit.Cream, false, true, TextAlignmentOptions.Left);
            UiKit.Place(brand.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 2f), new Vector2(110f, 64f));
            var brandSub = UiKit.Label(top.transform, "BrandSub", "BRIDGE HERITAGE  ·  中国廊桥文化遗产可视化", 13f, UiKit.Gold, true, false, TextAlignmentOptions.Left);
            UiKit.Place(brandSub.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(156f, -2f), new Vector2(520f, 30f));
            var brandName = UiKit.Label(top.transform, "BrandName", "数据可视化 × 信息可视化 × 三维交互", 12f, UiKit.Muted, false, false, TextAlignmentOptions.Left);
            UiKit.Place(brandName.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(156f, -24f), new Vector2(520f, 24f));

            var line = UiKit.RawRect(top.transform, "TopLine", new Color(0.85f, 0.70f, 0.35f, 0.28f));
            var lineRt = UiKit.Stretch(line.gameObject, 0f, 0f, 0f, 0f);
            lineRt.anchorMin = new Vector2(0f, 0f);
            lineRt.anchorMax = new Vector2(1f, 0f);
            lineRt.pivot = new Vector2(0.5f, 0f);
            lineRt.offsetMin = Vector2.zero;
            lineRt.offsetMax = new Vector2(0f, 1f);

            string[] navIds = { "home", "map", "typology", "lab", "archive", "story" };
            string[] navLabels = { "总览", "数据地图", "廊桥图鉴", "结构实验室", "代表档案", "数据故事" };
            for (int i = 0; i < navIds.Length; i++)
            {
                string id = navIds[i];
                var btn = UiKit.Button(top.transform, "Nav_" + id, navLabels[i], new Color(0f, 0f, 0f, 0f), UiKit.Cream, () => OnNav(id), 20f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-112f - (navIds.Length - 1 - i) * 142f, 0f);
                rt.sizeDelta = new Vector2(134f, 46f);
                navButtons[id] = btn;
            }

            var quit = UiKit.Button(top.transform, "BtnQuit", "退出", new Color(0.22f, 0.13f, 0.105f, 0.94f), UiKit.Cream, QuitApp, 18f, true);
            var quitRt = quit.GetComponent<RectTransform>();
            quitRt.anchorMin = new Vector2(1f, 0.5f);
            quitRt.anchorMax = new Vector2(1f, 0.5f);
            quitRt.pivot = new Vector2(1f, 0.5f);
            quitRt.anchoredPosition = new Vector2(-28f, 0f);
            quitRt.sizeDelta = new Vector2(74f, 42f);

            pagesRoot = new GameObject("PagesRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            pagesRoot.SetParent(root, false);
            pagesRoot.anchorMin = Vector2.zero;
            pagesRoot.anchorMax = Vector2.one;
            pagesRoot.pivot = new Vector2(0.5f, 0.5f);
            pagesRoot.offsetMin = Vector2.zero;
            pagesRoot.offsetMax = new Vector2(0f, -86f);

            BuildHomePage();
            BuildMapPage();
            BuildTypologyPage();
            BuildLabPage();
            BuildArchivePage();
            BuildStoryPage();
            BuildWorkshopPage();
        }

        private GameObject NewPage(string id)
        {
            var go = new GameObject("Page_" + id, typeof(RectTransform));
            go.transform.SetParent(pagesRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            pages[id] = go;
            go.SetActive(false);
            return go;
        }

        private static RectTransform TopLeft(GameObject go, float x, float y, float w, float h)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static RectTransform TopRight(GameObject go, float x, float y, float w, float h)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private TMP_Text T(Transform parent, string name, string text, float size, Color color, float x, float y, float w, float h, bool bold = false, bool serif = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var t = UiKit.Label(parent, name, text, size, color, bold, serif, align);
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return t;
        }

        private void AddPageDim(GameObject page, float alpha = 1f)
        {
            var dim = UiKit.RawRect(page.transform, "PageDim", new Color(0.025f, 0.06f, 0.05f, alpha), false);
            UiKit.Stretch(dim.gameObject);
        }

        private void AddSubDim(GameObject sub, float alpha = 0.98f)
        {
            var dim = UiKit.RawRect(sub.transform, "SubDim", new Color(0.025f, 0.06f, 0.05f, alpha), false);
            UiKit.Stretch(dim.gameObject);
        }

        private void PageHeader(GameObject page, string title, string subtitle)
        {
            T(page.transform, "Title", title, 38f, UiKit.Cream, 48f, 26f, 1000f, 54f, false, true);
            T(page.transform, "Subtitle", subtitle, 16f, UiKit.Muted, 50f, 80f, 1450f, 30f);
        }

        // ---------------------------------------------------------------- 总览（3 个子页面）

        private void BuildHomePage()
        {
            var page = NewPage("home");
            AddSubTabs(page, "home",
                new[] { "home_main", "home_metrics", "home_guide" },
                new[] { "总览首页", "数据速览", "阅读路径" });

            // 子页 1：封面
            var s0 = CreateSubPage(page, "home", "home_main");
            var panel = UiKit.Panel(s0.transform, "HeroPanel", new Color(0.055f, 0.11f, 0.093f, 0.86f), true);
            TopLeft(panel.gameObject, 36f, 40f, 760f, 858f);

            var accent = UiKit.RawRect(panel.transform, "Accent", UiKit.Gold);
            TopLeft(accent.gameObject, 36f, 62f, 4f, 150f);

            T(panel.transform, "Tag", "中国廊桥文化遗产 · 数据可视化与信息交互系统", 17f, UiKit.Gold, 60f, 64f, 650f, 28f, true);
            T(panel.transform, "HeroTitle", "跨越山水的\n木构记忆", 66f, UiKit.Cream, 58f, 106f, 660f, 190f, false, true);
            T(panel.transform, "HeroSub", "以公开数据为线索，拆解一座廊桥的分布、形制、结构与营造技艺。", 21f, UiKit.Muted, 62f, 312f, 640f, 70f);

            MakeStatCard(panel.transform, 60f, 410f, "2,193", "全国廊桥文物（座）");
            MakeStatCard(panel.transform, 280f, 410f, "15", "分布省区");
            MakeStatCard(panel.transform, 500f, 410f, "177", "修缮工程（项）");

            T(panel.transform, "HeroDesc", "从全国分布到单桥结构，从保护行动到营造工坊——\n在可探索的三维场景里，读懂廊桥为什么“长”在闽浙湘的山水之间。", 19f, UiKit.Cream, 62f, 568f, 640f, 80f);

            var btnExplore = UiKit.Button(panel.transform, "BtnExplore", "开始探索  →", UiKit.Primary, UiKit.Cream, () => ShowPage("map"), 23f, true);
            TopLeft(btnExplore.gameObject, 60f, 690f, 250f, 58f);
            var btnLab = UiKit.Button(panel.transform, "BtnLab", "打开结构实验室", UiKit.Wood, UiKit.Cream, () => ShowPage("lab"), 23f, true);
            TopLeft(btnLab.gameObject, 330f, 690f, 270f, 58f);

            T(panel.transform, "HeroNote", "全国汇总：廊桥保护三年行动公开成果  ·  三维模型为示意重建  ·  样本数据待逐条核验", 13f, UiKit.Muted, 62f, 802f, 660f, 30f);

            var credit = UiKit.Panel(s0.transform, "HomeCredit", new Color(0.04f, 0.08f, 0.07f, 0.78f), false);
            var creditRt = credit.rectTransform;
            creditRt.anchorMin = new Vector2(1f, 0f);
            creditRt.anchorMax = new Vector2(1f, 0f);
            creditRt.pivot = new Vector2(1f, 0f);
            creditRt.anchoredPosition = new Vector2(-36f, 36f);
            creditRt.sizeDelta = new Vector2(560f, 54f);
            var ct = UiKit.Label(credit.transform, "CreditText", "数据地图底图将在正式版接入自然资源部标准地图并标注审图号", 14f, UiKit.Muted, false, false, TextAlignmentOptions.Center);
            UiKit.Stretch(ct.gameObject, 16f, 0f, 16f, 0f);

            var btnMood = UiKit.Button(s0.transform, "BtnMood", "切换暮色", new Color(0.09f, 0.17f, 0.14f, 0.92f), UiKit.Gold, () => ToggleLandscapeMood(), 16f, true);
            var mrt = btnMood.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(1f, 0f);
            mrt.anchorMax = new Vector2(1f, 0f);
            mrt.pivot = new Vector2(1f, 0f);
            mrt.anchoredPosition = new Vector2(-36f, 106f);
            mrt.sizeDelta = new Vector2(196f, 44f);
            duskLabel = btnMood.GetComponentInChildren<TMP_Text>();

            // 子页 2：数据速览
            var s1 = CreateSubPage(page, "home", "home_metrics");
            AddSubDim(s1, 1f);
            T(s1.transform, "Title", "数据速览 · 指标与口径", 38f, UiKit.Cream, 48f, 26f, 1000f, 54f, false, true);
            T(s1.transform, "Subtitle", "先看数字，再看数字从哪里来：全国总量、省域格局与保护行动的关键指标。", 16f, UiKit.Muted, 50f, 80f, 1450f, 30f);

            var metrics = new (string value, string label, string note)[]
            {
                ("2,193", "全国廊桥文物（座）", "国家文物局 2026 年 4 月公开汇总"),
                ("15", "分布省区", "全国重点文物保护单位专项调查覆盖"),
                ("547", "福建廊桥（座）", "公开报道单列数量"),
                ("516", "湖南廊桥（座）", "公开报道单列数量"),
                ("296", "浙江廊桥（座）", "公布为不可移动文物的廊桥"),
                ("177", "修缮工程（项）", "廊桥保护三年行动投入 1.9 亿元")
            };
            for (int i = 0; i < metrics.Length; i++)
            {
                int col = i % 3, row = i / 3;
                float x = 48f + col * 612f;
                float y = 132f + row * 176f;
                var card = UiKit.Panel(s1.transform, "Metric_" + i, new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
                TopLeft(card.gameObject, x, y, 590f, 154f);
                T(card.transform, "Val", metrics[i].value, 48f, UiKit.Gold, 28f, 18f, 220f, 64f, true);
                T(card.transform, "Label", metrics[i].label, 21f, UiKit.Cream, 238f, 28f, 320f, 34f, true);
                T(card.transform, "Note", metrics[i].note, 14f, UiKit.Muted, 238f, 70f, 330f, 50f);
            }

            // 省域构成条：用一张分段条说明 2,193 座如何由三省与其余省区组成
            var comp = UiKit.Panel(s1.transform, "Composition", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(comp.gameObject, 48f, 486f, 1824f, 126f);
            T(comp.transform, "CTitle", "全国 2,193 座的省域构成", 17f, UiKit.Cream, 30f, 14f, 500f, 26f, true);
            T(comp.transform, "CNote", "其余 12 个省区合并统计，系统不推算单省数值", 14f, UiKit.Muted, 1280f, 16f, 520f, 24f, false, false, TextAlignmentOptions.TopRight);
            var compTrack = UiKit.RawRect(comp.transform, "CTrack", new Color(1f, 1f, 1f, 0.07f));
            TopLeft(compTrack.gameObject, 30f, 48f, 1764f, 24f);
            var compSegs = new (string name, int value, Color color)[]
            {
                ("福建", 547, UiKit.Gold),
                ("湖南", 516, UiKit.Primary),
                ("浙江", 296, new Color(0.45f, 0.65f, 0.78f, 1f)),
                ("其他 12 省区", 834, new Color(0.38f, 0.47f, 0.42f, 1f))
            };
            float segX = 30f;
            float segTotal = 547f + 516f + 296f + 834f;
            foreach (var seg in compSegs)
            {
                float w = 1764f * seg.value / segTotal;
                var bar = UiKit.RawRect(comp.transform, "CSeg_" + seg.name, seg.color);
                TopLeft(bar.gameObject, segX, 48f, w, 24f);
                segX += w;
            }
            T(comp.transform, "CLegend", "<color=#E0B45C><b>福建 547</b></color>  ·  <color=#3FA38B><b>湖南 516</b></color>  ·  <color=#73A6C7><b>浙江 296</b></color>  ·  <color=#8FA89A><b>其他 12 省区 834</b></color>", 15f, UiKit.Cream, 30f, 84f, 1760f, 28f);

            var metricNote = UiKit.Panel(s1.transform, "MetricNote", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(metricNote.gameObject, 48f, 624f, 1824f, 310f);
            T(metricNote.transform, "NTitle", "指标怎么读", 24f, UiKit.Cream, 30f, 22f, 400f, 36f, true);
            T(metricNote.transform, "N1", "<color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold) + "><b>廊桥文物总数</b></color>\n全国已知廊桥文物建筑单体总数，不等同于全部现存廊桥，也不等同于系统样本库。", 17f, UiKit.Cream, 30f, 78f, 560f, 110f);
            T(metricNote.transform, "N2", "<color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold) + "><b>省域数量</b></color>\n福建、湖南、浙江三省在公开报道中单列；其余 12 个省区合并为 834 座，系统不推算单省数值。", 17f, UiKit.Cream, 630f, 78f, 560f, 110f);
            T(metricNote.transform, "N3", "<color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold) + "><b>保护行动指标</b></color>\n基础信息采集 2,193 座、详细测绘 767 座、精细化测绘 247 座、全景影像 198 座；修缮工程 177 项。", 17f, UiKit.Cream, 1230f, 78f, 560f, 140f);
            T(metricNote.transform, "NSource", "来源：国家文物局《廊桥保护三年行动计划（2023—2025）》及 2026 年人民日报公开报道；省域数量来自福建、浙江文物部门公开材料。", 14f, UiKit.Muted, 30f, 240f, 1760f, 46f);

            // 子页 3：阅读路径
            var s2 = CreateSubPage(page, "home", "home_guide");
            AddSubDim(s2, 1f);
            T(s2.transform, "Title", "阅读路径 · 六条线索", 38f, UiKit.Cream, 48f, 26f, 1000f, 54f, false, true);
            T(s2.transform, "Subtitle", "不知道从哪里开始？按你的兴趣选一条路线，或者直接点开任意模块。", 16f, UiKit.Muted, 50f, 80f, 1450f, 30f);

            var routes = new (string tag, string title, string body)[]
            {
                ("路线 A · 5 分钟", "先看全局", "总览 → 数据地图 → 数据故事\n搞清全国有多少廊桥、分布在哪里、保护进展如何。"),
                ("路线 B · 结构迷", "拆开一座桥", "结构实验室 → 营造工坊 → 廊桥图鉴\n从三节苗、五节苗到六步搭建，理解编木拱为什么能承重。"),
                ("路线 C · 深度读", "从档案到比较", "代表廊桥档案 → 双桥对比 → 样本核验\n看单桥信息、比较差异，也看数据来源是否可靠。")
            };
            for (int i = 0; i < routes.Length; i++)
            {
                var card = UiKit.Panel(s2.transform, "Route_" + i, new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
                TopLeft(card.gameObject, 48f + i * 612f, 130f, 590f, 178f);
                T(card.transform, "Tag", routes[i].tag, 14f, UiKit.Gold, 24f, 18f, 500f, 24f, true);
                T(card.transform, "Title", routes[i].title, 28f, UiKit.Cream, 24f, 48f, 500f, 40f, false, true);
                T(card.transform, "Body", routes[i].body, 16f, UiKit.Cream, 24f, 94f, 540f, 70f);
            }

            T(s2.transform, "ModTitle", "全部模块", 24f, UiKit.Cream, 48f, 340f, 300f, 36f, true);
            var mods = new (string id, string title, string sub, string body)[]
            {
                ("home", "总览", "3 个子页", "封面、数据速览、阅读路径"),
                ("map", "数据地图", "4 个子页", "省域排行、数据总表、口径与地图、3D 展厅"),
                ("typology", "廊桥图鉴", "4 个子页", "桥型图鉴、年代演变、营造流程、3D 长廊"),
                ("lab", "结构实验室", "3 个子页", "构件拆解、受力原理、操作指南"),
                ("archive", "代表档案", "3 个子页", "单桥档案、双桥对比、样本核验"),
                ("story", "数据故事", "3 个子页", "核心结论、保护行动、数据口径"),
                ("workshop", "营造工坊", "3 个子页", "搭建挑战、工序手册、挑战记录")
            };
            for (int i = 0; i < mods.Length; i++)
            {
                int idx = i;
                var card = UiKit.Panel(s2.transform, "Mod_" + i, new Color(0.09f, 0.18f, 0.15f, 0.96f), true);
                TopLeft(card.gameObject, 48f + (i % 4) * 460f, 390f + (i / 4) * 242f, 438f, 218f);
                var b = card.gameObject.AddComponent<Button>();
                b.targetGraphic = card;
                b.onClick.AddListener(() => ShowPage(mods[idx].id));
                T(card.transform, "Title", mods[i].title, 28f, UiKit.Cream, 24f, 22f, 300f, 40f, false, true);
                T(card.transform, "Sub", mods[i].sub, 14f, UiKit.Gold, 24f, 68f, 160f, 24f, true);
                T(card.transform, "Body", mods[i].body, 16f, UiKit.Cream, 24f, 108f, 380f, 62f);
                T(card.transform, "Go", "进入  →", 15f, UiKit.Gold, 24f, 174f, 180f, 26f, true);
            }
        }

        private void MakeStatCard(Transform parent, float x, float y, string number, string label)
        {
            var card = UiKit.Panel(parent, "Stat_" + label, new Color(0.11f, 0.21f, 0.18f, 0.96f), false);
            TopLeft(card.gameObject, x, y, 204f, 126f);
            T(card.transform, "Num", number, 38f, UiKit.Gold, 18f, 16f, 172f, 52f, true);
            T(card.transform, "Label", label, 16f, UiKit.Muted, 18f, 72f, 176f, 36f);
        }

        // ---------------------------------------------------------------- 数据地图（3 个子页面）

        private void BuildMapPage()
        {
            var page = NewPage("map");
            AddPageDim(page);
            var mapShade = UiKit.RawRect(page.transform, "HeaderShade", new Color(0.02f, 0.045f, 0.04f, 0.97f), false);
            TopLeft(mapShade.gameObject, 0f, 0f, 1200f, 124f);
            PageHeader(page, "数据地图 · 全国分布", "全国 2,193 座廊桥分布在 15 个省区；从二维图表到三维数据展厅，换一种方式读全国分布。");
            AddSubTabs(page, "map",
                new[] { "map_rank", "map_table", "map_notes", "map_hall" },
                new[] { "省域排行", "数据总表", "口径与地图", "三维展厅" });

            // 子页 1：省域排行 + 柱阵
            var s0 = CreateSubPage(page, "map", "map_rank");
            var left = UiKit.Panel(s0.transform, "RankPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
            TopLeft(left.gameObject, 48f, 130f, 760f, 804f);
            T(left.transform, "RankTitle", "省域分布", 28f, UiKit.Cream, 30f, 24f, 500f, 40f, true);
            T(left.transform, "RankSub", "全国廊桥文物数量（座）", 15f, UiKit.Muted, 30f, 66f, 500f, 26f);

            var stats = BridgeRepository.ProvinceStats;
            int max = stats.Max(s => s.count);
            for (int i = 0; i < stats.Count; i++)
            {
                var s = stats[i];
                float rowY = 120f + i * 102f;
                T(left.transform, "Prov_" + i, s.name, 23f, s.aggregate ? UiKit.Muted : UiKit.Cream, 30f, rowY + 2f, 150f, 34f, true);
                var track = UiKit.RawRect(left.transform, "Track_" + i, new Color(1f, 1f, 1f, 0.075f));
                TopLeft(track.gameObject, 178f, rowY + 8f, 450f, 22f);
                var fill = UiKit.Panel(left.transform, "Fill_" + i, i == 0 ? UiKit.Gold : (i == 3 ? UiKit.Muted : UiKit.Primary), false);
                TopLeft(fill.gameObject, 178f, rowY + 8f, Mathf.Max(8f, 450f * s.count / max), 22f);
                T(left.transform, "Count_" + i, s.count.ToString("N0"), 25f, i == 0 ? UiKit.Gold : UiKit.Cream, 644f, rowY, 100f, 36f, true);
                T(left.transform, "Percent_" + i, (s.count / (float)BridgeRepository.TotalBridges * 100f).ToString("0.0") + "%", 14f, UiKit.Muted, 178f, rowY + 36f, 120f, 24f);
            }

            T(left.transform, "RankNote", "注：仅福建、湖南、浙江三省在公开报道中单列具体数量；\n其余 12 个省区合并显示为 834 座，不推测单省数值。", 14f, UiKit.Muted, 30f, 552f, 690f, 56f);

            T(left.transform, "QuickTitle", "快速查看", 20f, UiKit.Cream, 30f, 640f, 300f, 30f, true);
            string[] provs = { "全部", "福建", "湖南", "浙江" };
            for (int i = 0; i < provs.Length; i++)
            {
                string prov = provs[i];
                var btn = UiKit.Button(left.transform, "Quick_" + prov, prov, i == 0 ? UiKit.Primary : UiKit.BgPanel2, UiKit.Cream, () => SelectProvince(prov), 19f, false);
                TopLeft(btn.gameObject, 30f + i * 165f, 684f, 146f, 48f);
            }

            var right = UiKit.Panel(s0.transform, "MapRight", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
            TopLeft(right.gameObject, 832f, 130f, 1040f, 804f);
            T(right.transform, "MapTitle", "省域数据柱阵", 28f, UiKit.Cream, 36f, 24f, 600f, 40f, true);
            T(right.transform, "MapSub", "点击柱体查看省份详情；正式版将替换为标准地图底图 + 三维柱体", 15f, UiKit.Muted, 36f, 66f, 900f, 26f);

            var top3 = stats.Where(s => !s.aggregate).ToList();
            int maxTop = top3.Max(s => s.count);
            for (int i = 0; i < top3.Count; i++)
            {
                var s = top3[i];
                float h = Mathf.Lerp(90f, 330f, s.count / (float)maxTop);
                float x = 160f + i * 280f;
                var bar = UiKit.Panel(right.transform, "Bar_" + s.name, i == 0 ? UiKit.Gold : UiKit.Primary, true);
                TopLeft(bar.gameObject, x, 470f - h, 160f, h);
                var b = bar.gameObject.AddComponent<Button>();
                b.targetGraphic = bar;
                string prov = s.name;
                b.onClick.AddListener(() => SelectProvince(prov));
                T(bar.transform, "Val", s.count.ToString("N0"), 28f, new Color(0.04f, 0.08f, 0.07f), 0f, 16f, 160f, 40f, true, false, TextAlignmentOptions.Center);
                T(right.transform, "BarName_" + i, s.name, 22f, UiKit.Cream, x, 486f, 160f, 34f, true, false, TextAlignmentOptions.Center);
                T(right.transform, "BarPct_" + i, (s.count / (float)BridgeRepository.TotalBridges * 100f).ToString("0.0") + "%", 14f, UiKit.Muted, x, 522f, 160f, 24f, false, false, TextAlignmentOptions.Center);
            }
            T(right.transform, "OtherStat", "其他 12 省区合计 834 座  ·  全国合计 2,193 座", 18f, UiKit.Cream, 160f, 566f, 760f, 32f, true);
            T(right.transform, "OtherNote", "三省合计 1,359 座，占全国汇总的 62.0%", 15f, UiKit.Muted, 160f, 600f, 760f, 26f);

            var detail = UiKit.Panel(right.transform, "DetailCard", new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
            TopLeft(detail.gameObject, 36f, 640f, 968f, 136f);
            mapDetailText = T(detail.transform, "DetailText", "", 17f, UiKit.Cream, 24f, 20f, 920f, 100f);

            // 子页 2：数据总表
            var s1 = CreateSubPage(page, "map", "map_table");
            var table = UiKit.Panel(s1.transform, "MapTable", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(table.gameObject, 48f, 130f, 1824f, 804f);
            T(table.transform, "TTitle", "全国廊桥数据总表", 28f, UiKit.Cream, 30f, 22f, 500f, 40f, true);
            T(table.transform, "TSub", "省域数量来自公开汇总；演示样本数由当前 8 条样本实时统计。", 15f, UiKit.Muted, 30f, 64f, 900f, 26f);

            float[] colX = { 40f, 300f, 520f, 760f, 1020f, 1360f };
            string[] headers = { "地区", "廊桥数量（座）", "占全国比例", "演示样本（条）", "样本覆盖率", "说明" };
            for (int i = 0; i < headers.Length; i++)
                T(table.transform, "H_" + i, headers[i], 16f, UiKit.Gold, colX[i], 112f, i == 5 ? 420f : 260f, 28f, true);
            var hline = UiKit.RawRect(table.transform, "HLine", new Color(0.85f, 0.70f, 0.35f, 0.35f));
            TopLeft(hline.gameObject, 40f, 148f, 1740f, 2f);

            var sampleGroups = BridgeRepository.Bridges.GroupBy(b => b.province).ToDictionary(g => g.Key, g => g.Count());
            var rows = new List<(string name, int count, string note, bool aggregate)>();
            foreach (var s in stats) rows.Add((s.name, s.count, s.aggregate ? "公开汇总未单列" : "公开报道单列", s.aggregate));
            rows.Add(("全国合计", BridgeRepository.TotalBridges, "15 个省区", false));

            for (int i = 0; i < rows.Count; i++)
            {
                float y = 166f + i * 92f;
                if (i % 2 == 0)
                {
                    var bg = UiKit.RawRect(table.transform, "RowBg_" + i, new Color(1f, 1f, 1f, 0.035f));
                    TopLeft(bg.gameObject, 28f, y - 6f, 1768f, 78f);
                }
                bool total = i == rows.Count - 1;
                Color c = total ? UiKit.Gold : UiKit.Cream;
                T(table.transform, "RName_" + i, rows[i].name, 20f, c, colX[0], y, 240f, 32f, true);
                T(table.transform, "RCount_" + i, rows[i].count.ToString("N0"), 24f, c, colX[1], y - 2f, 200f, 36f, true);
                T(table.transform, "RPct_" + i, (rows[i].count / (float)BridgeRepository.TotalBridges * 100f).ToString("0.0") + "%", 19f, UiKit.Cream, colX[2], y + 2f, 180f, 30f);
                int sampleCount;
                if (rows[i].aggregate)
                {
                    int named = (sampleGroups.ContainsKey("福建") ? sampleGroups["福建"] : 0)
                              + (sampleGroups.ContainsKey("湖南") ? sampleGroups["湖南"] : 0)
                              + (sampleGroups.ContainsKey("浙江") ? sampleGroups["浙江"] : 0);
                    sampleCount = System.Math.Max(0, BridgeRepository.Bridges.Count - named);
                }
                else if (total)
                {
                    sampleCount = BridgeRepository.Bridges.Count;
                }
                else
                {
                    sampleCount = sampleGroups.ContainsKey(rows[i].name) ? sampleGroups[rows[i].name] : 0;
                }
                T(table.transform, "RSample_" + i, sampleCount + " 条", 19f, UiKit.Cream, colX[3], y + 2f, 200f, 30f);
                string cover = rows[i].count > 0 ? (sampleCount / (float)rows[i].count * 100f).ToString("0.00") + "%" : "—";
                T(table.transform, "RCover_" + i, cover, 18f, UiKit.Muted, colX[4], y + 2f, 200f, 30f);
                T(table.transform, "RNote_" + i, rows[i].note, 16f, UiKit.Muted, colX[5], y + 2f, 420f, 30f);
            }
            T(table.transform, "TableNote", "说明：样本覆盖率 = 当前演示样本数 ÷ 该地区廊桥数量。8 条样本仅用于功能验证，覆盖率为观测值，不代表全国真实抽样比例。", 15f, UiKit.Muted, 40f, 700f, 1740f, 50f);

            // 子页 3：口径与地图
            var s2 = CreateSubPage(page, "map", "map_notes");
            var srcPanel = UiKit.Panel(s2.transform, "SourcePanel", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(srcPanel.gameObject, 48f, 130f, 800f, 804f);
            T(srcPanel.transform, "STitle", "数据来源与处理流程", 28f, UiKit.Cream, 30f, 22f, 600f, 40f, true);
            T(srcPanel.transform, "SSub", "先有来源，再有图表：每一类数字都保留出处。", 15f, UiKit.Muted, 30f, 64f, 700f, 26f);
            var steps = new (string idx, string title, string body)[]
            {
                ("01", "公开汇总采集", "国家文物局、人民日报及福建、浙江文物部门公开报道；记录发布时间与统计口径。"),
                ("02", "字段整理", "统一省域名、数量单位、年份、桥型、文保级别等字段；缺失字段留空，不做猜测。"),
                ("03", "口径统一", "区分“廊桥文物总数”“省域公布数量”“系统演示样本”三类数据，图表中分别标注。"),
                ("04", "人工核验", "正式版对 80—120 条单体样本进行双来源核对，并标记 A/B/C 置信度与核验日期。")
            };
            for (int i = 0; i < steps.Length; i++)
            {
                float y = 118f + i * 154f;
                var card = UiKit.Panel(srcPanel.transform, "Step_" + i, new Color(0.09f, 0.18f, 0.15f, 0.94f), false);
                TopLeft(card.gameObject, 30f, y, 740f, 132f);
                T(card.transform, "Idx", steps[i].idx, 28f, UiKit.Gold, 20f, 16f, 60f, 40f, true);
                T(card.transform, "Title", steps[i].title, 21f, UiKit.Cream, 82f, 18f, 300f, 32f, true);
                T(card.transform, "Body", steps[i].body, 16f, UiKit.Cream, 82f, 56f, 630f, 64f);
            }

            var mapPanel = UiKit.Panel(s2.transform, "MapNotePanel", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(mapPanel.gameObject, 880f, 130f, 992f, 804f);
            T(mapPanel.transform, "MTitle", "标准地图使用说明", 28f, UiKit.Cream, 30f, 22f, 600f, 40f, true);
            T(mapPanel.transform, "MSub", "当前版本暂未接入底图；正式版按校内展示范围处理。", 15f, UiKit.Muted, 30f, 64f, 900f, 26f);
            var checks = new (string tag, string title, string body)[]
            {
                ("01", "下载标准地图", "从自然资源部标准地图服务网站（bzdt.ch.mnr.gov.cn）下载所需比例尺与范围的标准图。"),
                ("02", "保留审图号", "使用标准地图时标注审图号；系统界面与说明书中都保留来源信息。"),
                ("03", "公开前送审", "对地图进行编辑、裁切、缩放或叠加专题数据后公开使用的，需按规定送审。"),
                ("04", "校内展示优先", "毕业答辩与校内展示阶段先使用授权素材；是否公开上线、如何公开，之后再确认。")
            };
            for (int i = 0; i < checks.Length; i++)
            {
                float y = 118f + i * 144f;
                var card = UiKit.Panel(mapPanel.transform, "Check_" + i, new Color(0.09f, 0.18f, 0.15f, 0.94f), false);
                TopLeft(card.gameObject, 30f, y, 932f, 122f);
                T(card.transform, "Idx", checks[i].tag, 22f, UiKit.Gold, 22f, 16f, 60f, 34f, true);
                T(card.transform, "Title", checks[i].title, 20f, UiKit.Cream, 80f, 18f, 300f, 32f, true);
                T(card.transform, "Body", checks[i].body, 16f, UiKit.Cream, 80f, 54f, 820f, 58f);
            }
            T(mapPanel.transform, "MNote", "当前实现：柱阵 + 排行 + 筛选 + 详情，不展示未经授权的行政区划底图。", 16f, UiKit.Gold, 30f, 730f, 920f, 34f, true);

            // 子页 4：三维数据展厅
            var s3 = CreateSubPage(page, "map", "map_hall");
            var hp = UiKit.Panel(s3.transform, "HallRight", new Color(0.045f, 0.09f, 0.08f, 0.90f), true);
            TopLeft(hp.gameObject, 1448f, 136f, 424f, 824f);
            T(hp.transform, "Kicker", "3D DATA HALL · 三维数据展厅", 14f, UiKit.Gold, 26f, 22f, 370f, 24f, true);
            hallProvinceTitle = T(hp.transform, "PTitle", "福建", 40f, UiKit.Cream, 26f, 56f, 370f, 54f, false, true);
            var hallLine = UiKit.RawRect(hp.transform, "Line", new Color(0.85f, 0.70f, 0.35f, 0.35f));
            TopLeft(hallLine.gameObject, 26f, 114f, 372f, 2f);
            hallProvinceBody = T(hp.transform, "PBody", "", 16f, UiKit.Cream, 26f, 130f, 372f, 430f);
            hallProvinceBody.lineSpacing = 8f;
            var legend = UiKit.Panel(hp.transform, "Legend", new Color(0.09f, 0.18f, 0.15f, 0.92f), false);
            TopLeft(legend.gameObject, 24f, 570f, 376f, 112f);
            T(legend.transform, "LTitle", "数据柱与颜色", 14f, UiKit.Gold, 16f, 12f, 340f, 22f, true);
            T(legend.transform, "LBody", "柱高 = 廊桥文物数量\n金色 福建 · 青绿 湖南 · 蓝灰 浙江 · 灰绿 其他 12 省区", 14f, UiKit.Cream, 16f, 40f, 344f, 58f);
            var btnHallAuto = UiKit.Button(hp.transform, "HallAuto", "自动旋转：关", new Color(0.10f, 0.19f, 0.16f, 0.96f), UiKit.Cream, () => ToggleExhibitAuto(hallAutoLabel), 16f, true);
            TopLeft(btnHallAuto.gameObject, 24f, 694f, 182f, 44f);
            hallAutoLabel = btnHallAuto.GetComponentInChildren<TMP_Text>();
            var btnHallReset = UiKit.Button(hp.transform, "HallReset", "重置视角", new Color(0.10f, 0.19f, 0.16f, 0.96f), UiKit.Cream, () => ResetDataHallView(), 16f, true);
            TopLeft(btnHallReset.gameObject, 218f, 694f, 182f, 44f);
            var btnHallBack = UiKit.Button(hp.transform, "HallBack", "查看二维柱阵  →", UiKit.Primary, UiKit.Cream, () => ShowSubpage("map", "map_rank"), 17f, true);
            TopLeft(btnHallBack.gameObject, 24f, 748f, 376f, 46f);

            var hint = UiKit.Panel(s3.transform, "HallHint", new Color(0.045f, 0.09f, 0.08f, 0.84f), false);
            TopLeft(hint.gameObject, 48f, 812f, 430f, 150f);
            T(hint.transform, "HTitle", "三维数据展厅 · 怎么读", 18f, UiKit.Gold, 22f, 14f, 360f, 26f, true);
            T(hint.transform, "HBody", "· 柱高映射廊桥数量，颜色区分省域\n· 点击柱体，右侧查看省域详情\n· 右键拖动旋转 · 滚轮缩放\n· 时间轴墙展示 8 条演示样本的年代分布", 14f, UiKit.Cream, 22f, 48f, 386f, 96f);
            RefreshHallProvinceUI();
            RefreshExhibitHighlights();
        }

        private void SelectProvince(string province)
        {
            selectedProvinceName = province;
            if (mapDetailText != null)
            {
                if (province == "全部")
                {
                    mapDetailText.text = "<b>全国汇总</b>　2,193 座廊桥 · 15 个省区\n福建 547 座、湖南 516 座、浙江 296 座；修缮工程 177 项、投入 1.9 亿元。";
                }
                else if (province == "其他 12 省区")
                {
                    mapDetailText.text = "<b>其他 12 省区</b>　合计 834 座\n公开报道未单列其余省区具体数量，系统不做推测，正式版将以官方全量名录补全。";
                }
                else
                {
                    var list = BridgeRepository.ByProvince(province);
                    string names = list.Count > 0 ? string.Join("、", list.Select(b => b.name)) : "样本库暂无该省记录";
                    mapDetailText.text = "<b>" + province + "</b>　" + (province == "福建" ? "547" : province == "湖南" ? "516" : "296") + " 座（全国汇总）\n演示样本：" + names + "。点击“代表档案”可查看详情。";
                }
            }
            RefreshHallProvinceUI();
            RefreshExhibitHighlights();
        }

        private void RefreshHallProvinceUI()
        {
            if (hallProvinceTitle == null || hallProvinceBody == null) return;
            string p = string.IsNullOrEmpty(selectedProvinceName) ? "福建" : selectedProvinceName;
            string gold = "#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold);
            if (p == "全部")
            {
                hallProvinceTitle.text = "全国汇总";
                hallProvinceBody.text = "<size=40><color=" + gold + "><b>2,193</b></color> <size=60%>座</size></size>\n" +
                    "<size=86%>15 个省区 · 修缮工程 177 项</size>\n\n" +
                    "<color=" + gold + "><b>展厅读法</b></color>\n" +
                    "柱高代表廊桥文物数量；福建、湖南、浙江单列，其他 12 省区合并为 834 座。\n\n" +
                    "点击任意一根数据柱，查看对应省区的汇总与演示样本。";
                return;
            }
            if (p == "其他 12 省区")
            {
                hallProvinceTitle.text = "其他 12 省区";
                hallProvinceBody.text = "<size=40><color=" + gold + "><b>834</b></color> <size=60%>座</size></size>\n" +
                    "<size=86%>占全国汇总 38.0%</size>\n\n" +
                    "<color=" + gold + "><b>统计口径</b></color>\n" +
                    "公开报道未单列其余省区数量，因此合并显示，系统不推算单省数值。\n\n" +
                    "<color=" + gold + "><b>演示样本</b></color>\n" +
                    "程阳永济桥（广西）、地坪风雨桥（贵州）共 2 条。\n\n" +
                    "正式版将用官方全量名录补全省域与单桥记录。";
                return;
            }
            int count = p == "福建" ? 547 : (p == "湖南" ? 516 : (p == "浙江" ? 296 : 0));
            float pct = count / (float)BridgeRepository.TotalBridges * 100f;
            var samples = BridgeRepository.ByProvince(p);
            string sampleNames = samples.Count > 0
                ? string.Join("、", samples.Select(b => b.name)) + "（共 " + samples.Count + " 条）"
                : "当前演示样本暂无该省单桥记录，正式版将优先补充。";
            hallProvinceTitle.text = p;
            hallProvinceBody.text = "<size=40><color=" + gold + "><b>" + count.ToString("N0") + "</b></color> <size=60%>座</size></size>\n" +
                "<size=86%>占全国汇总 " + pct.ToString("0.0") + "%</size>\n\n" +
                "<color=" + gold + "><b>演示样本</b></color>\n" + sampleNames + "\n\n" +
                (p == "福建"
                    ? "福建是闽浙木拱廊桥的核心分布区之一，宁德屏南、寿宁等地保存了多座国保木拱廊桥。"
                    : p == "湖南"
                        ? "湖南是公开汇总中廊桥数量第二大省；当前演示样本尚未覆盖湖南单体廊桥，正式版将优先补充。"
                        : "浙江南部泰顺、庆元等地保存了北涧桥、溪东桥、如龙桥、三条桥等木拱廊桥实例。");
        }

        // ---------------------------------------------------------------- 廊桥图鉴（3 个子页面）

        private void BuildTypologyPage()
        {
            var page = NewPage("typology");
            AddPageDim(page);
            var typShade = UiKit.RawRect(page.transform, "HeaderShade", new Color(0.02f, 0.045f, 0.04f, 0.97f), false);
            TopLeft(typShade.gameObject, 0f, 0f, 1200f, 124f);
            PageHeader(page, "廊桥图鉴 · 知识可视化", "从桥型、年代到营造工序；再走进三维图鉴长廊，在四个展台之间比较四类廊桥的形制差异。");
            AddSubTabs(page, "typology",
                new[] { "typo_types", "typo_era", "typo_craft", "typo_hall" },
                new[] { "桥型图鉴", "年代演变", "营造流程", "三维长廊" });

            // 子页 1：桥型图鉴
            var s0 = CreateSubPage(page, "typology", "typo_types");
            for (int i = 0; i < TypologyData.Length; i++)
            {
                int idx = i;
                var card = UiKit.Panel(s0.transform, "Type_" + i, new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
                TopLeft(card.gameObject, 48f + i * 462f, 130f, 438f, 224f);
                var b = card.gameObject.AddComponent<Button>();
                b.targetGraphic = card;
                b.onClick.AddListener(() => SelectTypologyType(idx));
                typologyCards.Add(card);
                T(card.transform, "Tag", TypologyData[i].tag, 14f, UiKit.Gold, 24f, 20f, 390f, 24f, true);
                T(card.transform, "Title", TypologyData[i].title, 30f, UiKit.Cream, 24f, 50f, 390f, 42f, false, true);
                T(card.transform, "Desc", TypologyData[i].desc, 16f, UiKit.Cream, 24f, 102f, 390f, 76f);
                T(card.transform, "Rep", TypologyData[i].rep, 14f, UiKit.Muted, 24f, 184f, 390f, 24f);
            }

            var detail = UiKit.Panel(s0.transform, "TypoDetail", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(detail.gameObject, 48f, 378f, 1824f, 556f);
            typoDetailTag = T(detail.transform, "DTag", "", 15f, UiKit.Gold, 34f, 28f, 300f, 26f, true);
            typoDetailTitle = T(detail.transform, "DTitle", "", 42f, UiKit.Cream, 34f, 62f, 700f, 58f, false, true);
            typoDetailBody = T(detail.transform, "DBody", "", 20f, UiKit.Cream, 34f, 138f, 960f, 110f);
            typoDetailMeta = T(detail.transform, "DMeta", "", 17f, UiKit.Muted, 34f, 270f, 1000f, 80f);
            var tip = UiKit.Panel(detail.transform, "TipCard", new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
            TopLeft(tip.gameObject, 1080f, 54f, 700f, 430f);
            T(tip.transform, "TTag", "怎么读这座桥", 15f, UiKit.Gold, 28f, 24f, 300f, 24f, true);
            T(tip.transform, "TTitle", "先看结构，再看形制", 28f, UiKit.Cream, 28f, 60f, 620f, 42f, false, true);
            T(tip.transform, "TBody", "廊桥的差异不只在屋顶和桥亭，更在“靠什么承重”：\n\n· 木拱廊桥：编木拱承重，短木长木相互咬合\n· 风雨桥：木梁桥面 + 廊屋 + 桥亭\n· 石拱廊桥：石拱券承重，上覆廊屋\n· 平廊桥：石梁或木梁承重，廊屋覆盖\n\n看完卡片，去“结构实验室”拆开一架木拱，会更容易理解。", 17f, UiKit.Cream, 28f, 114f, 640f, 270f);
            var btnLab = UiKit.Button(s0.transform, "GoLab", "进入结构实验室  →", UiKit.Primary, UiKit.Cream, () => ShowPage("lab"), 18f, true);
            TopRight(btnLab.gameObject, 48f, 90f, 240f, 38f);
            SelectTypologyType(0);

            // 子页 2：年代演变
            var s1 = CreateSubPage(page, "typology", "typo_era");
            var tl = UiKit.Panel(s1.transform, "TimelinePanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(tl.gameObject, 48f, 130f, 1824f, 190f);
            T(tl.transform, "TLTitle", "年代演变", 24f, UiKit.Cream, 28f, 18f, 200f, 34f, true);
            T(tl.transform, "TLSub", "时间线展示 6 个年代段的样本分布；样本数来自当前 8 条演示样本。", 14f, UiKit.Muted, 180f, 24f, 700f, 26f);
            var line = UiKit.RawRect(tl.transform, "TLLine", new Color(0.85f, 0.70f, 0.35f, 0.35f));
            TopLeft(line.gameObject, 54f, 120f, 1710f, 2f);
            string[] eras = { "唐", "宋", "元", "明", "清", "近现代" };
            for (int i = 0; i < eras.Length; i++)
            {
                float x = 120f + i * 292f;
                var dot = UiKit.Panel(tl.transform, "Dot_" + i, i == 1 || i == 4 ? UiKit.Gold : UiKit.Primary, false);
                TopLeft(dot.gameObject, x, 110f, 22f, 22f);
                T(tl.transform, "Era_" + i, eras[i], 20f, UiKit.Cream, x - 26f, 60f, 90f, 30f, true, false, TextAlignmentOptions.Center);
                int sampleCount = BridgeRepository.Bridges.Count(b => b.era == eras[i]);
                T(tl.transform, "EraCount_" + i, "样本 " + sampleCount, 13f, UiKit.Muted, x - 40f, 142f, 120f, 22f, false, false, TextAlignmentOptions.Center);
            }

            var eraPanel = UiKit.Panel(s1.transform, "EraPanel", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(eraPanel.gameObject, 48f, 340f, 900f, 594f);
            T(eraPanel.transform, "ETitle", "演示样本的年代分布", 24f, UiKit.Cream, 30f, 22f, 400f, 36f, true);
            T(eraPanel.transform, "ESub", "样本量较小，仅用于验证时间线交互", 14f, UiKit.Muted, 30f, 64f, 500f, 24f);
            int maxEra = Mathf.Max(1, eras.Max(e => BridgeRepository.Bridges.Count(b => b.era == e)));
            for (int i = 0; i < eras.Length; i++)
            {
                int count = BridgeRepository.Bridges.Count(b => b.era == eras[i]);
                float y = 118f + i * 72f;
                T(eraPanel.transform, "EL_" + i, eras[i], 19f, UiKit.Cream, 34f, y, 90f, 30f, true);
                var track = UiKit.RawRect(eraPanel.transform, "ET_" + i, new Color(1f, 1f, 1f, 0.075f));
                TopLeft(track.gameObject, 130f, y + 8f, 570f, 18f);
                var fill = UiKit.Panel(eraPanel.transform, "EF_" + i, count > 0 ? (i == 1 || i == 4 ? UiKit.Gold : UiKit.Primary) : UiKit.BgPanel2, false);
                TopLeft(fill.gameObject, 130f, y + 8f, Mathf.Max(6f, 570f * count / maxEra), 18f);
                T(eraPanel.transform, "EV_" + i, count + " 条", 18f, count > 0 ? UiKit.Cream : UiKit.Muted, 724f, y, 120f, 30f, true);
            }
            T(eraPanel.transform, "ENote", "当前样本：宋 2、明 2、清 3、近现代 1；唐、元暂无样本。\n正式版扩充至 80—120 条后，再观察年代演变趋势。", 15f, UiKit.Muted, 30f, 526f, 820f, 50f);

            var eraRead = UiKit.Panel(s1.transform, "EraRead", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(eraRead.gameObject, 972f, 340f, 900f, 594f);
            T(eraRead.transform, "RTitle", "年代解读", 24f, UiKit.Cream, 30f, 22f, 400f, 36f, true);
            var eraCards = new (string title, string body)[]
            {
                ("宋 · 早期实例", "部分木拱廊桥可追溯至宋代，桥址多位于闽浙山区溪流与古道交汇处，是理解早期编木拱形制的重要线索。"),
                ("明 · 形制成熟", "明代实例在浙南、闽东北出现，桥屋、桥亭与编木拱组合更成熟，地方匠作传统逐渐稳定。"),
                ("清 · 普及与保存", "清代廊桥数量增多，留存实例也更丰富；北涧桥、地坪风雨桥、千乘桥等均属这一时期的代表。"),
                ("近现代 · 延续与更新", "近现代风雨桥仍承担村寨公共生活功能；部分廊桥经历重建与修缮，体现“活态遗产”的延续。")
            };
            for (int i = 0; i < eraCards.Length; i++)
            {
                var card = UiKit.Panel(eraRead.transform, "EraCard_" + i, new Color(0.09f, 0.18f, 0.15f, 0.94f), false);
                TopLeft(card.gameObject, 30f, 78f + i * 122f, 840f, 106f);
                T(card.transform, "Title", eraCards[i].title, 19f, UiKit.Gold, 22f, 14f, 360f, 28f, true);
                T(card.transform, "Body", eraCards[i].body, 15f, UiKit.Cream, 22f, 46f, 790f, 52f);
            }

            // 子页 3：营造流程
            var s2 = CreateSubPage(page, "typology", "typo_craft");
            var craft = UiKit.Panel(s2.transform, "CraftPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(craft.gameObject, 48f, 130f, 1824f, 410f);
            T(craft.transform, "CraftTitle", "营造技艺流程", 24f, UiKit.Cream, 28f, 18f, 300f, 34f, true);
            T(craft.transform, "CraftSub", "选木 → 编拱 → 架桥 → 铺面 → 建廊", 15f, UiKit.Muted, 236f, 25f, 500f, 26f);
            var steps = BridgeRepository.CraftSteps;
            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var card = UiKit.Panel(craft.transform, "Step_" + i, new Color(0.09f, 0.18f, 0.15f, 0.96f), false);
                TopLeft(card.gameObject, 28f + i * 356f, 76f, 336f, 306f);
                T(card.transform, "Index", step.index, 34f, UiKit.Gold, 22f, 16f, 80f, 44f, true);
                T(card.transform, "Title", step.title, 28f, UiKit.Cream, 22f, 64f, 280f, 42f, false, true);
                T(card.transform, "Sub", step.subtitle, 15f, UiKit.Gold, 22f, 108f, 290f, 24f, true);
                T(card.transform, "Desc", step.description, 16f, UiKit.Cream, 22f, 146f, 292f, 142f);
            }

            var link = UiKit.Panel(s2.transform, "CraftLinkPanel", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(link.gameObject, 48f, 560f, 1824f, 374f);
            T(link.transform, "LTitle", "工序对应的构件", 24f, UiKit.Cream, 30f, 22f, 400f, 36f, true);
            T(link.transform, "LSub", "左侧是知识流程，右侧是三维构件；去结构实验室逐个点选，或去营造工坊动手搭一次。", 15f, UiKit.Muted, 300f, 28f, 1000f, 26f);
            var links = new (string step, string part, string desc)[]
            {
                ("01 选木", "基础与备料", "选择杉木等耐腐木材，控制含水率与弯曲度。"),
                ("02 编拱", "下拱 · 三节苗 / 上拱 · 五节苗", "短木与长木交错穿插，形成互承的编木拱系统。"),
                ("03 架桥", "桥台与基础", "在临时支架上拼装拱骨，调整矢高与节点。"),
                ("04 铺面", "横梁 / 桥面与桥板", "铺设横梁与桥面板，把桥面荷载传给拱骨。"),
                ("05 建廊", "廊屋立柱 / 屋顶 / 栏杆", "立柱架梁、覆盖屋顶，形成遮风避雨的廊屋。")
            };
            for (int i = 0; i < links.Length; i++)
            {
                var card = UiKit.Panel(link.transform, "Link_" + i, new Color(0.09f, 0.18f, 0.15f, 0.94f), false);
                TopLeft(card.gameObject, 30f + i * 350f, 82f, 332f, 166f);
                T(card.transform, "Step", links[i].step, 18f, UiKit.Gold, 18f, 14f, 200f, 28f, true);
                T(card.transform, "Part", links[i].part, 17f, UiKit.Cream, 18f, 46f, 296f, 48f, true);
                T(card.transform, "Desc", links[i].desc, 14f, UiKit.Muted, 18f, 96f, 296f, 56f);
            }
            var btnLab2 = UiKit.Button(link.transform, "BtnGoLab2", "去结构实验室  →", UiKit.Primary, UiKit.Cream, () => ShowPage("lab"), 19f, true);
            TopLeft(btnLab2.gameObject, 30f, 278f, 260f, 54f);
            var btnWork = UiKit.Button(link.transform, "BtnGoWorkshop", "去营造工坊挑战  →", UiKit.Wood, UiKit.Cream, () => ShowPage("workshop"), 19f, true);
            TopLeft(btnWork.gameObject, 306f, 278f, 280f, 54f);

            // 子页 4：三维图鉴长廊
            var s3 = CreateSubPage(page, "typology", "typo_hall");
            var tp = UiKit.Panel(s3.transform, "GalleryRight", new Color(0.045f, 0.09f, 0.08f, 0.90f), true);
            TopLeft(tp.gameObject, 1448f, 136f, 424f, 824f);
            T(tp.transform, "Kicker", "3D GALLERY · 三维图鉴长廊", 14f, UiKit.Gold, 26f, 22f, 370f, 24f, true);
            hallTypoTag = T(tp.transform, "TTag", "闽浙山区代表", 15f, UiKit.Gold, 26f, 54f, 370f, 24f, true);
            hallTypoTitle = T(tp.transform, "TTitle", "木拱廊桥", 38f, UiKit.Cream, 26f, 82f, 370f, 54f, false, true);
            var tline = UiKit.RawRect(tp.transform, "Line", new Color(0.85f, 0.70f, 0.35f, 0.35f));
            TopLeft(tline.gameObject, 26f, 146f, 372f, 2f);
            hallTypoBody = T(tp.transform, "TBody", "", 17f, UiKit.Cream, 26f, 162f, 370f, 170f);
            hallTypoBody.lineSpacing = 8f;
            hallTypoMeta = T(tp.transform, "TMeta", "", 16f, UiKit.Cream, 26f, 348f, 370f, 280f);
            hallTypoMeta.lineSpacing = 8f;
            var btnGalAuto = UiKit.Button(tp.transform, "GalleryAuto", "自动旋转：关", new Color(0.10f, 0.19f, 0.16f, 0.96f), UiKit.Cream, () => ToggleExhibitAuto(galleryAutoLabel), 16f, true);
            TopLeft(btnGalAuto.gameObject, 24f, 694f, 182f, 44f);
            galleryAutoLabel = btnGalAuto.GetComponentInChildren<TMP_Text>();
            var btnGalReset = UiKit.Button(tp.transform, "GalleryReset", "重置视角", new Color(0.10f, 0.19f, 0.16f, 0.96f), UiKit.Cream, () => ResetGalleryView(), 16f, true);
            TopLeft(btnGalReset.gameObject, 218f, 694f, 182f, 44f);
            var btnGalBack = UiKit.Button(tp.transform, "GalleryBack", "返回桥型图鉴  →", UiKit.Primary, UiKit.Cream, () => ShowSubpage("typology", "typo_types"), 17f, true);
            TopLeft(btnGalBack.gameObject, 24f, 748f, 376f, 46f);

            var ghint = UiKit.Panel(s3.transform, "GalleryHint", new Color(0.045f, 0.09f, 0.08f, 0.84f), false);
            TopLeft(ghint.gameObject, 48f, 812f, 430f, 150f);
            T(ghint.transform, "HTitle", "三维图鉴长廊 · 怎么读", 18f, UiKit.Gold, 22f, 14f, 360f, 26f, true);
            T(ghint.transform, "HBody", "· 四个展台对应四类廊桥：木拱、风雨、石拱、平廊\n· 点击展台或模型，右侧查看形制与分布\n· 右键拖动旋转 · 滚轮缩放\n· 想读结构细节，可继续进入结构实验室", 14f, UiKit.Cream, 22f, 48f, 386f, 96f);
            SelectTypologyType(selectedTypologyIndex);
        }

        private void SelectTypologyType(int index)
        {
            if (TypologyData == null || index < 0 || index >= TypologyData.Length) return;
            selectedTypologyIndex = index;
            var d = TypologyData[index];
            if (typoDetailTag != null) typoDetailTag.text = d.tag;
            if (typoDetailTitle != null) typoDetailTitle.text = d.title;
            if (typoDetailBody != null) typoDetailBody.text = d.desc;
            if (typoDetailMeta != null) typoDetailMeta.text = "<color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold) + "><b>" + d.rep + "</b></color>\n" + d.core + "\n" + d.dist;
            for (int i = 0; i < typologyCards.Count; i++)
            {
                if (typologyCards[i] != null)
                    typologyCards[i].color = i == index ? new Color(0.12f, 0.27f, 0.23f, 0.98f) : new Color(0.055f, 0.11f, 0.093f, 0.94f);
            }
            RefreshHallTypoUI();
            RefreshExhibitHighlights();
        }

        private void RefreshHallTypoUI()
        {
            if (hallTypoTitle == null) return;
            if (selectedTypologyIndex < 0 || selectedTypologyIndex >= TypologyData.Length) selectedTypologyIndex = 0;
            var d = TypologyData[selectedTypologyIndex];
            string gold = "#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold);
            if (hallTypoTag != null) hallTypoTag.text = d.tag;
            if (hallTypoTitle != null) hallTypoTitle.text = d.title;
            if (hallTypoBody != null) hallTypoBody.text = d.desc;
            if (hallTypoMeta != null)
                hallTypoMeta.text = "<color=" + gold + "><b>" + d.rep + "</b></color>\n\n" + d.core + "\n\n" + d.dist;
        }

        // ---------------------------------------------------------------- 结构实验室（3 个子页面）

        private void BuildLabPage()
        {
            var page = NewPage("lab");
            T(page.transform, "LabTitle", "结构实验室 · 3D 模型交互", 38f, UiKit.Cream, 48f, 26f, 900f, 54f, false, true);
            T(page.transform, "LabSub", "拆开一座廊桥，看三节苗与五节苗如何互相咬合。", 16f, UiKit.Muted, 50f, 80f, 1000f, 30f);
            AddSubTabs(page, "lab",
                new[] { "lab_parts", "lab_structure", "lab_guide" },
                new[] { "构件拆解", "受力原理", "操作指南" });

            // 子页 1：现有 3D 构件拆解界面
            var s0 = CreateSubPage(page, "lab", "lab_parts");
            var left = UiKit.Panel(s0.transform, "PartPanel", new Color(0.055f, 0.10f, 0.09f, 0.93f), true);
            TopLeft(left.gameObject, 36f, 126f, 330f, 828f);
            T(left.transform, "PartTitle", "构件图鉴", 24f, UiKit.Cream, 24f, 20f, 280f, 36f, true);
            T(left.transform, "PartSub", "点击构件名称或直接点击模型", 13f, UiKit.Muted, 24f, 56f, 280f, 24f);

            var parts = world.labBridge.parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                string pid = p.partId;
                var btn = UiKit.Button(left.transform, "PartBtn_" + pid, p.displayName, new Color(0.10f, 0.19f, 0.16f, 0.96f), UiKit.Cream, () => SelectLabPart(pid), 18f, true);
                TopLeft(btn.gameObject, 20f, 90f + i * 58f, 290f, 48f);
                labPartButtons[pid] = btn;
            }

            explodeButton = UiKit.Button(left.transform, "BtnExplode", "爆炸拆解", UiKit.Primary, UiKit.Cream, ToggleExplode, 20f, true);
            TopLeft(explodeButton.gameObject, 20f, 580f, 290f, 50f);
            var btnReset = UiKit.Button(left.transform, "BtnReset", "复位模型", UiKit.BgPanel2, UiKit.Cream, ResetLab, 19f, true);
            TopLeft(btnReset.gameObject, 20f, 640f, 290f, 50f);
            var btnAuto = UiKit.Button(left.transform, "BtnAuto", "自动旋转：关", UiKit.BgPanel2, UiKit.Cream, ToggleAutoRotate, 19f, true);
            TopLeft(btnAuto.gameObject, 20f, 700f, 290f, 50f);
            autoRotateLabel = btnAuto.GetComponentInChildren<TMP_Text>();
            var btnWorkshop = UiKit.Button(left.transform, "BtnWorkshop", "去营造工坊  →", UiKit.Wood, UiKit.Cream, () => ShowPage("workshop"), 20f, true);
            TopLeft(btnWorkshop.gameObject, 20f, 760f, 290f, 52f);

            var info = UiKit.Panel(s0.transform, "InfoPanel", new Color(0.055f, 0.10f, 0.09f, 0.94f), true);
            TopRight(info.gameObject, 36f, 126f, 400f, 500f);
            T(info.transform, "InfoTag", "构件档案", 14f, UiKit.Gold, 26f, 22f, 200f, 24f, true);
            labInfoTitle = T(info.transform, "InfoTitle", "", 28f, UiKit.Cream, 26f, 54f, 350f, 76f, false, true);
            labInfoBody = T(info.transform, "InfoBody", "", 17f, UiKit.Cream, 26f, 140f, 348f, 320f);

            var hint = UiKit.Panel(s0.transform, "LabHint", new Color(0.03f, 0.06f, 0.055f, 0.78f), false);
            TopRight(hint.gameObject, 36f, 642f, 400f, 72f);
            var ht = UiKit.Label(hint.transform, "HintText", "右键拖动旋转  ·  滚轮缩放\n左键点击构件查看说明", 14f, UiKit.Muted, false, false, TextAlignmentOptions.Center);
            UiKit.Stretch(ht.gameObject, 10f, 6f, 10f, 6f);

            // 子页 2：受力原理
            var s1 = CreateSubPage(page, "lab", "lab_structure");
            var theory = UiKit.Panel(s1.transform, "TheoryPanel", new Color(0.055f, 0.10f, 0.09f, 0.94f), true);
            TopLeft(theory.gameObject, 36f, 126f, 540f, 828f);
            T(theory.transform, "ThTitle", "编木拱如何受力", 28f, UiKit.Cream, 28f, 24f, 460f, 40f, true);
            T(theory.transform, "ThSub", "用“相互挤压”代替钉铆，把竖向荷载分散到两岸桥台。", 15f, UiKit.Muted, 28f, 66f, 480f, 26f);
            var thCards = new (string tag, string title, string body)[]
            {
                ("01", "三节苗 · 下拱", "下层拱骨由短木与长木相接，形成第一道拱形受力线；两端落在桥台上，把荷载向两岸传递。"),
                ("02", "五节苗 · 上拱", "上层拱骨与三节苗上下交错、相互穿插；节点处木材彼此挤压，使分离的杆件形成整体。"),
                ("03", "横梁与桥面", "横梁把两侧拱架连成整体；桥面板铺在横梁上，把行人与桥屋荷载传给拱骨。"),
                ("04", "廊屋与屋顶", "立柱把屋顶荷载传到桥面与拱架；屋顶遮风避雨，减少木构受潮腐朽，延长廊桥寿命。")
            };
            for (int i = 0; i < thCards.Length; i++)
            {
                var card = UiKit.Panel(theory.transform, "ThCard_" + i, new Color(0.09f, 0.18f, 0.15f, 0.94f), false);
                TopLeft(card.gameObject, 28f, 112f + i * 166f, 484f, 146f);
                T(card.transform, "Tag", thCards[i].tag, 18f, UiKit.Gold, 20f, 14f, 60f, 28f, true);
                T(card.transform, "Title", thCards[i].title, 20f, UiKit.Cream, 70f, 14f, 380f, 30f, true);
                T(card.transform, "Body", thCards[i].body, 15f, UiKit.Cream, 20f, 52f, 444f, 82f);
            }

            var tasks = UiKit.Panel(s1.transform, "TaskPanel", new Color(0.055f, 0.10f, 0.09f, 0.94f), true);
            TopRight(tasks.gameObject, 36f, 126f, 400f, 828f);
            T(tasks.transform, "TaTitle", "观察任务", 24f, UiKit.Cream, 26f, 24f, 340f, 36f, true);
            T(tasks.transform, "TaSub", "切回“构件拆解”，边看模型边完成：", 14f, UiKit.Muted, 26f, 64f, 340f, 24f);
            T(tasks.transform, "TaBody", "① 找到“下拱 · 三节苗”，点击它，看它在桥台两侧的落点。\n\n② 点“上拱 · 五节苗”，观察它与下拱在高度和方向上的交错。\n\n③ 点击“爆炸拆解”，从侧面看八类构件如何分层。\n\n④ 点击“复位模型”，再打开“自动旋转”，看廊桥的完整轮廓。\n\n⑤ 去“营造工坊”，按六步顺序自己搭一次。", 17f, UiKit.Cream, 26f, 112f, 348f, 520f);
            var btnToParts = UiKit.Button(tasks.transform, "BtnToParts", "切到构件拆解  →", UiKit.Primary, UiKit.Cream, () => ShowSubpage("lab", "lab_parts"), 18f, true);
            TopLeft(btnToParts.gameObject, 26f, 720f, 348f, 54f);

            // 子页 3：操作指南
            var s2 = CreateSubPage(page, "lab", "lab_guide");
            var guide = UiKit.Panel(s2.transform, "GuidePanel", new Color(0.055f, 0.10f, 0.09f, 0.96f), true);
            TopLeft(guide.gameObject, 360f, 170f, 1200f, 700f);
            T(guide.transform, "GTitle", "结构实验室 · 操作指南", 32f, UiKit.Cream, 40f, 28f, 700f, 46f, true);
            T(guide.transform, "GSub", "所有操作都可以用鼠标完成，不需要键盘。", 15f, UiKit.Muted, 40f, 78f, 600f, 26f);
            var guides = new (string key, string title, string body)[]
            {
                ("右键拖动", "旋转视角", "按住鼠标右键拖动，绕廊桥旋转观察。"),
                ("滚轮", "缩放模型", "向上滚放大，向下滚缩小；双击“复位模型”回到初始视角。"),
                ("左键点击", "选择构件", "直接点击模型上的任意构件，或点击左侧构件名称。"),
                ("爆炸拆解", "分层查看", "点击“爆炸拆解”，八类构件前后上下分开；再次点击“合拢模型”恢复。"),
                ("自动旋转", "整体浏览", "打开自动旋转，模型缓慢转动；右键拖动后会自动停止。"),
                ("营造工坊", "动手搭建", "按六步顺序选择构件，顺序错误会给出提示并计次。")
            };
            for (int i = 0; i < guides.Length; i++)
            {
                int col = i % 2, row = i / 2;
                var card = UiKit.Panel(guide.transform, "GCard_" + i, new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
                TopLeft(card.gameObject, 40f + col * 560f, 126f + row * 170f, 540f, 146f);
                T(card.transform, "Key", guides[i].key, 18f, UiKit.Gold, 22f, 16f, 180f, 28f, true);
                T(card.transform, "Title", guides[i].title, 22f, UiKit.Cream, 22f, 48f, 400f, 32f, true);
                T(card.transform, "Body", guides[i].body, 15f, UiKit.Cream, 22f, 86f, 494f, 50f);
            }
            var btnCloseGuide = UiKit.Button(guide.transform, "BtnCloseGuide", "开始操作  →", UiKit.Primary, UiKit.Cream, () => ShowSubpage("lab", "lab_parts"), 20f, true);
            TopLeft(btnCloseGuide.gameObject, 40f, 640f, 260f, 48f);
        }

        // ---------------------------------------------------------------- 代表档案（3 个子页面）

        private void BuildArchivePage()
        {
            var page = NewPage("archive");
            AddPageDim(page);
            PageHeader(page, "代表廊桥档案", "公开样本库 · 当前为 8 条演示样本，正式版扩充至 80—120 条并逐条核验来源。");
            AddSubTabs(page, "archive",
                new[] { "archive_single", "archive_compare", "archive_verify" },
                new[] { "单桥档案", "双桥对比", "样本核验" });

            archiveList.Clear();
            archiveList.AddRange(BridgeRepository.Bridges);

            // 子页 1：单桥档案
            var s0 = CreateSubPage(page, "archive", "archive_single");
            var left = UiKit.Panel(s0.transform, "ArchiveList", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
            TopLeft(left.gameObject, 48f, 130f, 600f, 804f);
            T(left.transform, "ListTitle", "廊桥名录", 26f, UiKit.Cream, 26f, 20f, 300f, 36f, true);
            T(left.transform, "ListSub", "按名称排序 · 演示样本", 14f, UiKit.Muted, 26f, 56f, 400f, 24f);

            for (int i = 0; i < archiveList.Count; i++)
            {
                int idx = i;
                var b = archiveList[i];
                var btn = UiKit.Button(left.transform, "ArchiveItem_" + i, "", new Color(0.09f, 0.17f, 0.145f, 0.96f), UiKit.Cream, () => SelectArchive(idx), 18f, true);
                TopLeft(btn.gameObject, 20f, 92f + i * 86f, 560f, 76f);
                var t = btn.GetComponentInChildren<TMP_Text>();
                if (t != null)
                {
                    t.alignment = TextAlignmentOptions.Left;
                    t.text = "<b>" + b.name + "</b>  <size=14><color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Muted) + ">" + b.province + " · " + b.era + " · " + b.bridgeType + "</color></size>";
                    t.rectTransform.offsetMin = new Vector2(18f, 4f);
                }
                archiveButtons.Add(btn);
            }

            var right = UiKit.Panel(s0.transform, "ArchiveDetail", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
            TopLeft(right.gameObject, 680f, 130f, 1192f, 804f);
            T(right.transform, "DetailTag", "单桥档案", 14f, UiKit.Gold, 40f, 30f, 200f, 24f, true);
            archiveName = T(right.transform, "ArchiveName", "", 46f, UiKit.Cream, 40f, 62f, 900f, 64f, false, true);
            archiveMeta = T(right.transform, "ArchiveMeta", "", 19f, UiKit.Gold, 42f, 138f, 1080f, 34f, true);
            archiveDesc = T(right.transform, "ArchiveDesc", "", 20f, UiKit.Cream, 42f, 196f, 1080f, 110f);
            archiveSource = T(right.transform, "ArchiveSource", "", 14f, UiKit.Muted, 42f, 318f, 1080f, 30f);

            MakeArchiveStat(right.transform, 42f, 372f, "长度", out archiveLen);
            MakeArchiveStat(right.transform, 400f, 372f, "跨度", out archiveSpan);
            MakeArchiveStat(right.transform, 758f, 372f, "年代", out archiveYear);

            var btnCmp = UiKit.Button(right.transform, "BtnGoCompare", "去双桥对比  →", UiKit.Primary, UiKit.Cream, () => ShowSubpage("archive", "archive_compare"), 19f, true);
            TopLeft(btnCmp.gameObject, 42f, 560f, 250f, 54f);
            var btnVerify = UiKit.Button(right.transform, "BtnGoVerify", "查看样本核验", UiKit.BgPanel2, UiKit.Cream, () => ShowSubpage("archive", "archive_verify"), 19f, true);
            TopLeft(btnVerify.gameObject, 310f, 560f, 250f, 54f);
            var btnGoLab = UiKit.Button(right.transform, "BtnGoLab", "去结构实验室看桥  →", UiKit.Wood, UiKit.Cream, () => ShowPage("lab"), 19f, true);
            TopLeft(btnGoLab.gameObject, 578f, 560f, 300f, 54f);

            var sourceNote = UiKit.Panel(right.transform, "SourceNote", new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
            TopLeft(sourceNote.gameObject, 42f, 640f, 1108f, 136f);
            T(sourceNote.transform, "SNTag", "数据说明", 14f, UiKit.Gold, 22f, 14f, 120f, 22f, true);
            T(sourceNote.transform, "SNBody", "当前 8 条样本用于验证界面、图表与交互流程，来源字段统一标注为“公开资料整理（演示样本）”。正式提交前将扩充至 80—120 条，并逐条补充官方名录、学术文献或文物部门公开材料，记录核验日期与置信度。", 15f, UiKit.Cream, 22f, 42f, 1060f, 80f);

            SelectArchive(0);

            // 子页 2：双桥对比
            var s1 = CreateSubPage(page, "archive", "archive_compare");
            MakeCompareCard(s1.transform, 48f, "桥 A", out cmpNameA, out cmpMetaA, 0);
            MakeCompareCard(s1.transform, 984f, "桥 B", out cmpNameB, out cmpMetaB, 1);
            var table = UiKit.Panel(s1.transform, "CompareTable", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(table.gameObject, 48f, 414f, 1824f, 520f);
            T(table.transform, "CTitle", "逐项对比", 24f, UiKit.Cream, 30f, 20f, 300f, 34f, true);
            T(table.transform, "CSub", "金色标出两桥存在差异的字段；点击上方“上一座 / 下一座”切换对比对象。", 14f, UiKit.Muted, 170f, 26f, 700f, 24f);
            T(table.transform, "CHField", "字段", 15f, UiKit.Gold, 40f, 84f, 220f, 26f, true);
            T(table.transform, "CH_A", "桥 A", 15f, UiKit.Gold, 320f, 84f, 300f, 26f, true);
            T(table.transform, "CH_B", "桥 B", 15f, UiKit.Gold, 1080f, 84f, 300f, 26f, true);
            var cmpHeadLine = UiKit.RawRect(table.transform, "CHLine", new Color(0.85f, 0.70f, 0.35f, 0.32f));
            TopLeft(cmpHeadLine.gameObject, 30f, 118f, 1760f, 2f);
            string[] cmpFields = { "省份 / 城市", "年代", "桥型", "保护级别", "长度", "跨度", "坐标（演示值）" };
            for (int i = 0; i < cmpFields.Length; i++)
            {
                float y = 132f + i * 50f;
                if (i % 2 == 0)
                {
                    var rowBg = UiKit.RawRect(table.transform, "CRow_" + i, new Color(1f, 1f, 1f, 0.035f));
                    TopLeft(rowBg.gameObject, 26f, y - 4f, 1768f, 46f);
                }
                T(table.transform, "CF_" + i, cmpFields[i], 16f, UiKit.Muted, 40f, y, 260f, 30f, true);
                cmpValueA[i] = T(table.transform, "CVA_" + i, "", 17f, UiKit.Cream, 320f, y, 720f, 30f);
                cmpValueB[i] = T(table.transform, "CVB_" + i, "", 17f, UiKit.Cream, 1080f, y, 700f, 30f);
            }
            RefreshCompareView();

            // 子页 3：样本核验
            var s2 = CreateSubPage(page, "archive", "archive_verify");
            var verify = UiKit.Panel(s2.transform, "VerifyPanel", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(verify.gameObject, 48f, 130f, 1824f, 804f);
            T(verify.transform, "VTitle", "样本核验表", 26f, UiKit.Cream, 30f, 20f, 400f, 36f, true);
            T(verify.transform, "VSub", "8 条演示样本的字段与来源状态；核验状态为“待核验”。", 14f, UiKit.Muted, 240f, 26f, 800f, 24f);

            float[] vx = { 36f, 130f, 300f, 420f, 560f, 750f, 870f, 990f, 1120f };
            string[] vh = { "编号", "名称", "省份", "城市", "桥型", "年代", "长度/m", "跨度/m", "来源状态" };
            for (int i = 0; i < vh.Length; i++)
                T(verify.transform, "VH_" + i, vh[i], 15f, UiKit.Gold, vx[i], 84f, i == 8 ? 640f : 160f, 26f, true);
            var vline = UiKit.RawRect(verify.transform, "VLine", new Color(0.85f, 0.70f, 0.35f, 0.35f));
            TopLeft(vline.gameObject, 30f, 114f, 1760f, 2f);
            for (int i = 0; i < BridgeRepository.Bridges.Count; i++)
            {
                var b = BridgeRepository.Bridges[i];
                float y = 126f + i * 54f;
                if (i % 2 == 0)
                {
                    var bg = UiKit.RawRect(verify.transform, "VBg_" + i, new Color(1f, 1f, 1f, 0.035f));
                    TopLeft(bg.gameObject, 26f, y - 4f, 1768f, 48f);
                }
                T(verify.transform, "VId_" + i, b.id, 15f, UiKit.Muted, vx[0], y, 90f, 28f);
                T(verify.transform, "VName_" + i, b.name, 16f, UiKit.Cream, vx[1], y, 170f, 28f, true);
                T(verify.transform, "VProv_" + i, b.province, 15f, UiKit.Cream, vx[2], y, 100f, 28f);
                T(verify.transform, "VCity_" + i, b.city, 15f, UiKit.Muted, vx[3], y, 130f, 28f);
                T(verify.transform, "VType_" + i, b.bridgeType, 15f, UiKit.Cream, vx[4], y, 180f, 28f);
                T(verify.transform, "VEra_" + i, b.era, 15f, UiKit.Cream, vx[5], y, 100f, 28f);
                T(verify.transform, "VLen_" + i, b.length.ToString("0.#"), 15f, UiKit.Cream, vx[6], y, 100f, 28f);
                T(verify.transform, "VSpan_" + i, b.span.ToString("0.#"), 15f, UiKit.Cream, vx[7], y, 100f, 28f);
                T(verify.transform, "VSrc_" + i, "公开资料整理 · 待逐条核验", 15f, UiKit.Coral, vx[8], y, 480f, 28f);
            }

            var flow = UiKit.Panel(verify.transform, "VerifyFlow", new Color(0.09f, 0.18f, 0.15f, 0.96f), false);
            TopLeft(flow.gameObject, 30f, 604f, 1080f, 170f);
            T(flow.transform, "FTitle", "核验流程", 19f, UiKit.Gold, 22f, 14f, 200f, 28f, true);
            T(flow.transform, "FBody", "① 官方名录 / 文物部门公开材料 → ② 学术论文或权威报道 → ③ 两条来源交叉核对字段 → ④ 标记 A/B/C 置信度、核验日期与备注。\n核验不一致时保留原始记录，不擅自修改；无法确认的字段留空并在界面标注“待核验”。", 15f, UiKit.Cream, 22f, 46f, 1030f, 108f);
            var plan = UiKit.Panel(verify.transform, "VerifyPlan", new Color(0.09f, 0.18f, 0.15f, 0.96f), false);
            TopLeft(plan.gameObject, 1140f, 604f, 654f, 170f);
            T(plan.transform, "PTitle", "扩充计划", 19f, UiKit.Gold, 22f, 14f, 200f, 28f, true);
            T(plan.transform, "PBody", "8 条 → 80—120 条：优先补齐闽浙木拱廊桥代表实例，再补充侗族风雨桥、石拱廊桥与平廊桥；每条记录至少保留 2 个可追溯来源。", 15f, UiKit.Cream, 22f, 46f, 610f, 96f);
        }

        private void MakeArchiveStat(Transform parent, float x, float y, string label, out TMP_Text valueText)
        {
            var card = UiKit.Panel(parent, "Stat_" + label, new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
            TopLeft(card.gameObject, x, y, 330f, 150f);
            T(card.transform, "Label", label, 14f, UiKit.Muted, 22f, 16f, 120f, 24f, true);
            valueText = T(card.transform, "Value", "", 28f, UiKit.Gold, 22f, 42f, 286f, 92f, true);
        }

        private void SelectArchive(int index)
        {
            if (index < 0 || index >= archiveList.Count) return;
            selectedArchiveIndex = index;
            var b = archiveList[index];
            if (archiveName != null) archiveName.text = b.name;
            if (archiveMeta != null) archiveMeta.text = b.province + " · " + b.city + "　|　" + b.era + "（约 " + b.startYear + " 年）　|　" + b.bridgeType + "　|　" + b.protectionLevel;
            if (archiveDesc != null) archiveDesc.text = b.description;
            if (archiveSource != null) archiveSource.text = "资料来源：" + b.source;
            if (archiveLen != null) archiveLen.text = b.length.ToString("0.#") + " m";
            if (archiveSpan != null) archiveSpan.text = b.span.ToString("0.#") + " m";
            if (archiveYear != null) archiveYear.text = b.era + "\n约 " + b.startYear + " 年"; // 两行显示，卡片高度已留足
            for (int i = 0; i < archiveButtons.Count; i++)
            {
                var img = archiveButtons[i].targetGraphic as Image;
                if (img != null) img.color = i == index ? new Color(0.18f, 0.42f, 0.37f, 1f) : new Color(0.09f, 0.17f, 0.145f, 0.96f);
            }
        }

        private void MakeCompareCard(Transform parent, float x, string tag, out TMP_Text nameText, out TMP_Text metaText, int which)
        {
            var card = UiKit.Panel(parent, "CompareCard_" + tag, new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(card.gameObject, x, 130f, 888f, 260f);
            T(card.transform, "Tag", tag, 14f, UiKit.Gold, 26f, 18f, 160f, 24f, true);
            nameText = T(card.transform, "Name", "", 34f, UiKit.Cream, 26f, 50f, 700f, 48f, false, true);
            metaText = T(card.transform, "Meta", "", 16f, UiKit.Muted, 26f, 104f, 820f, 60f);
            int w = which;
            var prev = UiKit.Button(card.transform, "Prev_" + tag, "← 上一座", UiKit.BgPanel2, UiKit.Cream, () => ChangeCompare(w, -1), 17f, true);
            TopLeft(prev.gameObject, 26f, 190f, 150f, 44f);
            var next = UiKit.Button(card.transform, "Next_" + tag, "下一座 →", UiKit.Primary, UiKit.Cream, () => ChangeCompare(w, 1), 17f, true);
            TopLeft(next.gameObject, 190f, 190f, 150f, 44f);
        }

        private void ChangeCompare(int which, int delta)
        {
            if (archiveList.Count == 0) return;
            if (which == 0)
            {
                compareIndexA = (compareIndexA + delta + archiveList.Count) % archiveList.Count;
                if (compareIndexA == compareIndexB) compareIndexB = (compareIndexB + 1) % archiveList.Count;
            }
            else
            {
                compareIndexB = (compareIndexB + delta + archiveList.Count) % archiveList.Count;
                if (compareIndexA == compareIndexB) compareIndexA = (compareIndexA + 1) % archiveList.Count;
            }
            RefreshCompareView();
        }

        private void RefreshCompareView()
        {
            if (archiveList.Count == 0) return;
            compareIndexA = Mathf.Clamp(compareIndexA, 0, archiveList.Count - 1);
            compareIndexB = Mathf.Clamp(compareIndexB, 0, archiveList.Count - 1);
            var a = archiveList[compareIndexA];
            var b = archiveList[compareIndexB];
            if (cmpNameA != null) cmpNameA.text = a.name;
            if (cmpMetaA != null) cmpMetaA.text = a.province + " · " + a.city + "　|　" + a.era + "（约 " + a.startYear + " 年）　|　" + a.bridgeType + "\n" + a.protectionLevel + "　|　长度约 " + a.length.ToString("0.#") + " m　|　跨度约 " + a.span.ToString("0.#") + " m";
            if (cmpNameB != null) cmpNameB.text = b.name;
            if (cmpMetaB != null) cmpMetaB.text = b.province + " · " + b.city + "　|　" + b.era + "（约 " + b.startYear + " 年）　|　" + b.bridgeType + "\n" + b.protectionLevel + "　|　长度约 " + b.length.ToString("0.#") + " m　|　跨度约 " + b.span.ToString("0.#") + " m";
            string[] valsA =
            {
                a.province + " · " + a.city,
                a.era + "（约 " + a.startYear + " 年）",
                a.bridgeType,
                a.protectionLevel,
                "约 " + a.length.ToString("0.#") + " m",
                "约 " + a.span.ToString("0.#") + " m",
                a.lng.ToString("0.00") + ", " + a.lat.ToString("0.00")
            };
            string[] valsB =
            {
                b.province + " · " + b.city,
                b.era + "（约 " + b.startYear + " 年）",
                b.bridgeType,
                b.protectionLevel,
                "约 " + b.length.ToString("0.#") + " m",
                "约 " + b.span.ToString("0.#") + " m",
                b.lng.ToString("0.00") + ", " + b.lat.ToString("0.00")
            };
            for (int i = 0; i < cmpValueA.Length; i++)
            {
                bool diff = valsA[i] != valsB[i];
                Color c = diff ? UiKit.Gold : UiKit.Cream;
                if (cmpValueA[i] != null)
                {
                    cmpValueA[i].text = valsA[i];
                    cmpValueA[i].color = c;
                }
                if (cmpValueB[i] != null)
                {
                    cmpValueB[i].text = valsB[i];
                    cmpValueB[i].color = c;
                }
            }
        }

        // ---------------------------------------------------------------- 数据故事（3 个子页面）

        private void BuildStoryPage()
        {
            var page = NewPage("story");
            AddPageDim(page);
            PageHeader(page, "数据故事 · 结论", "把数据放回山水与木构之中：廊桥为什么集中在闽浙湘，保护行动又走到了哪一步。");
            AddSubTabs(page, "story",
                new[] { "story_insights", "story_progress", "story_notes" },
                new[] { "核心结论", "保护行动", "数据口径" });

            // 子页 1：核心结论
            var s0 = CreateSubPage(page, "story", "story_insights");
            var cards = new (string title, string body)[]
            {
                ("01  三省占六成", "福建 547 座、湖南 516 座、浙江 296 座，合计 1,359 座，占全国 2,193 座的 62.0%。廊桥的分布与闽浙湘山区的溪流、古道、木构匠作传统高度相关。"),
                ("02  木拱是地域名片", "木拱廊桥以编木拱为核心结构，三节苗与五节苗交错形成互承体系，是浙南、闽东北山地聚落最具辨识度的桥梁形制。"),
                ("03  保护从普查走向精细", "三年行动完成 2,193 座基础信息采集与图像收录，767 座详细测绘、247 座精细化测绘、198 座全景影像留存，并实施修缮工程 177 项、投入 1.9 亿元。")
            };
            for (int i = 0; i < cards.Length; i++)
            {
                var card = UiKit.Panel(s0.transform, "Insight_" + i, new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
                TopLeft(card.gameObject, 48f + i * 614f, 130f, 590f, 206f);
                T(card.transform, "Title", cards[i].title, 26f, UiKit.Gold, 26f, 24f, 520f, 40f, false, true);
                T(card.transform, "Body", cards[i].body, 17f, UiKit.Cream, 26f, 78f, 536f, 110f);
            }

            var stackPanel = UiKit.Panel(s0.transform, "StackPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(stackPanel.gameObject, 48f, 360f, 1824f, 360f);
            T(stackPanel.transform, "STitle", "全国廊桥数量构成", 24f, UiKit.Cream, 30f, 22f, 400f, 36f, true);
            T(stackPanel.transform, "SSub", "以全国合计 2,193 座为 100%，按省份拆分；其他 12 省区合并显示。", 14f, UiKit.Muted, 30f, 62f, 800f, 24f);
            float barX = 36f, barY = 120f, barW = 1752f, barH = 58f;
            var segs = new (string name, int count, Color color, string note)[]
            {
                ("福建", 547, UiKit.Gold, "25.0%"),
                ("湖南", 516, UiKit.Primary, "23.5%"),
                ("浙江", 296, UiKit.Wood, "13.5%"),
                ("其他 12 省区", 834, new Color(0.38f, 0.47f, 0.43f, 0.9f), "38.0%")
            };
            float cursor = barX;
            for (int i = 0; i < segs.Length; i++)
            {
                float w = barW * segs[i].count / (float)BridgeRepository.TotalBridges;
                var seg = UiKit.Panel(stackPanel.transform, "Seg_" + i, segs[i].color, false);
                TopLeft(seg.gameObject, cursor, barY, w, barH);
                cursor += w;
                T(stackPanel.transform, "SegLbl_" + i, segs[i].name, 18f, segs[i].color == UiKit.Gold ? new Color(0.05f, 0.08f, 0.07f) : UiKit.Cream, cursor - w + 14f, barY + 16f, w - 20f, 30f, true);
                T(stackPanel.transform, "Legend_" + i, segs[i].name + "　" + segs[i].count.ToString("N0") + " 座　" + segs[i].note, 16f, UiKit.Cream, 36f + i * 438f, 220f, 420f, 30f, true);
            }
            T(stackPanel.transform, "StackNote", "读法：三省合计 1,359 座，占 62.0%；其他 12 省区合计 834 座，占 38.0%。公开报道未单列其他省区数值，因此这里只做合并展示，不拆分为单省柱形。", 15f, UiKit.Muted, 36f, 276f, 1720f, 54f);

            var how = UiKit.Panel(s0.transform, "HowPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(how.gameObject, 48f, 744f, 1824f, 190f);
            T(how.transform, "HTitle", "结论是怎么得出的", 21f, UiKit.Gold, 28f, 18f, 320f, 32f, true);
            T(how.transform, "HBody", "结论 01：547 + 516 + 296 = 1,359；1,359 ÷ 2,193 ≈ 62.0%。结论 02：来自木拱廊桥结构知识与样本桥型对照。结论 03：来自三年行动公开成果中的测绘、影像与修缮指标。每个结论都对应可追溯的数据来源，详细口径见“数据口径”子页。", 16f, UiKit.Cream, 28f, 58f, 1760f, 106f);

            // 子页 2：保护行动
            var s1 = CreateSubPage(page, "story", "story_progress");
            var prog = UiKit.Panel(s1.transform, "ProgressPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(prog.gameObject, 48f, 130f, 1824f, 410f);
            T(prog.transform, "ProgTitle", "保护行动进度", 28f, UiKit.Cream, 30f, 22f, 300f, 38f, true);
            T(prog.transform, "ProgSub", "公开汇总口径，进度条以全国 2,193 座为基数；修缮工程按项目数单列。", 15f, UiKit.Muted, 30f, 62f, 800f, 24f);
            var rows = new (string label, int value, string valueText)[]
            {
                ("基础信息采集与图像收录", 2193, "2,193 / 2,193 座"),
                ("详细测绘", 767, "767 / 2,193 座"),
                ("精细化测绘", 247, "247 / 2,193 座"),
                ("全景影像留存", 198, "198 / 2,193 座"),
                ("修缮工程", 177, "177 项 · 1.9 亿元")
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 112f + i * 54f;
                T(prog.transform, "RLabel_" + i, rows[i].label, 18f, UiKit.Cream, 32f, y, 300f, 28f, true);
                var track = UiKit.RawRect(prog.transform, "RTrack_" + i, new Color(1f, 1f, 1f, 0.075f));
                TopLeft(track.gameObject, 340f, y + 7f, 1080f, 16f);
                float ratio = Mathf.Clamp01(rows[i].value / (float)BridgeRepository.TotalBridges);
                var fill = UiKit.Panel(prog.transform, "RFill_" + i, i == 0 ? UiKit.Gold : UiKit.Primary, false);
                TopLeft(fill.gameObject, 340f, y + 7f, Mathf.Max(10f, 1080f * ratio), 16f);
                T(prog.transform, "RValue_" + i, rows[i].valueText, 17f, UiKit.Gold, 1450f, y, 340f, 28f, true);
            }

            var three = new (string val, string label, string note)[]
            {
                ("2,193", "基础信息与影像", "全国已知廊桥文物全部留取信息影像"),
                ("767", "详细测绘", "约占全国廊桥文物的 35.0%"),
                ("177", "修缮工程", "投入经费总计 1.9 亿元")
            };
            for (int i = 0; i < three.Length; i++)
            {
                var card = UiKit.Panel(s1.transform, "PStat_" + i, new Color(0.09f, 0.18f, 0.15f, 0.96f), false);
                TopLeft(card.gameObject, 48f + i * 614f, 566f, 590f, 170f);
                T(card.transform, "Val", three[i].val, 42f, UiKit.Gold, 26f, 16f, 200f, 58f, true);
                T(card.transform, "Label", three[i].label, 20f, UiKit.Cream, 230f, 26f, 320f, 32f, true);
                T(card.transform, "Note", three[i].note, 15f, UiKit.Muted, 230f, 68f, 330f, 60f);
            }
            var pnote = UiKit.Panel(s1.transform, "PNote", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(pnote.gameObject, 48f, 756f, 1824f, 178f);
            T(pnote.transform, "PNTitle", "保护行动的关键转变", 21f, UiKit.Gold, 28f, 18f, 400f, 32f, true);
            T(pnote.transform, "PNBody", "从“抢救性修缮”走向“调查—测绘—建档—修缮—展示”的系统保护：2,193 座廊桥全部留取信息影像，767 座完成详细测绘，247 座完成精细化测绘，198 座留有全景影像；全国开展修缮工程 177 项、投入 1.9 亿元。数据说明：各项比例均以 2,193 座为分母，修缮工程为项目数，不与座数直接相除。", 16f, UiKit.Cream, 28f, 58f, 1760f, 104f);

            // 子页 3：数据口径
            var s2 = CreateSubPage(page, "story", "story_notes");
            var left = UiKit.Panel(s2.transform, "SourceList", new Color(0.055f, 0.11f, 0.093f, 0.96f), false);
            TopLeft(left.gameObject, 48f, 130f, 900f, 804f);
            T(left.transform, "LTitle", "数据来源", 28f, UiKit.Cream, 30f, 22f, 400f, 40f, true);
            T(left.transform, "LSub", "宏观、省域、样本三类数据分开标注，避免混用。", 15f, UiKit.Muted, 30f, 64f, 700f, 26f);
            var sources = new (string tag, string title, string body)[]
            {
                ("宏观汇总", "全国 2,193 座 · 15 省区 · 测绘与修缮", "国家文物局《廊桥保护三年行动计划（2023—2025）》公开成果；2026 年 4 月人民日报报道：全国已知廊桥文物 2,193 座，767 座完成详细测绘，247 座完成精细化测绘，198 座留有全景影像，开展修缮工程 177 项、投入 1.9 亿元。"),
                ("省域数据", "福建 547 · 湖南 516 · 浙江 296", "福建、湖南、浙江三省数量来自公开报道单列；浙江公布为不可移动文物的廊桥 296 座；其他 12 省区合并为 834 座，不推测单省数值。"),
                ("系统样本", "8 条演示样本", "万安桥、北涧桥、溪东桥、如龙桥、三条桥、程阳永济桥、地坪风雨桥、千乘桥。用于验证界面、图表与交互，来源字段统一标注“公开资料整理（演示样本）”，正式提交前逐条核验。")
            };
            for (int i = 0; i < sources.Length; i++)
            {
                var card = UiKit.Panel(left.transform, "Source_" + i, new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
                TopLeft(card.gameObject, 30f, 112f + i * 218f, 840f, 198f);
                T(card.transform, "Tag", sources[i].tag, 14f, UiKit.Gold, 22f, 14f, 120f, 24f, true);
                T(card.transform, "Title", sources[i].title, 20f, UiKit.Cream, 22f, 42f, 780f, 32f, true);
                T(card.transform, "Body", sources[i].body, 15f, UiKit.Cream, 22f, 82f, 790f, 106f);
            }

            var right = UiKit.Panel(s2.transform, "MethodList", new Color(0.055f, 0.11f, 0.093f, 0.96f), true);
            TopLeft(right.gameObject, 980f, 130f, 892f, 804f);
            T(right.transform, "MTitle", "处理过程与指标含义", 28f, UiKit.Cream, 30f, 22f, 500f, 40f, true);
            T(right.transform, "MSub", "从原始资料到界面上的每一个数字，中间经过四步。", 15f, UiKit.Muted, 30f, 64f, 700f, 26f);
            var methods = new (string idx, string title, string body)[]
            {
                ("01", "采集", "保存政策文件、新闻报道、文物部门材料与学术论文的原文、发布时间和链接。"),
                ("02", "清洗", "统一省域名、年代、桥型、保护级别、长度与跨度单位；无法确认的字段留空。"),
                ("03", "口径", "区分总数、分省数与样本数；比例公式统一为“部分 ÷ 2,193 × 100%”。"),
                ("04", "核验", "单体样本采用双来源交叉核对，标记 A/B/C 置信度；演示样本与正式数据分开显示。")
            };
            for (int i = 0; i < methods.Length; i++)
            {
                float y = 112f + i * 128f;
                var card = UiKit.Panel(right.transform, "Method_" + i, new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
                TopLeft(card.gameObject, 30f, y, 832f, 108f);
                T(card.transform, "Idx", methods[i].idx, 24f, UiKit.Gold, 20f, 16f, 56f, 34f, true);
                T(card.transform, "Title", methods[i].title, 20f, UiKit.Cream, 78f, 18f, 200f, 30f, true);
                T(card.transform, "Body", methods[i].body, 15f, UiKit.Cream, 78f, 52f, 730f, 46f);
            }
            var formula = UiKit.Panel(right.transform, "FormulaCard", new Color(0.12f, 0.17f, 0.14f, 0.98f), false);
            TopLeft(formula.gameObject, 30f, 640f, 832f, 134f);
            T(formula.transform, "FTitle", "口径提醒", 18f, UiKit.Gold, 22f, 14f, 200f, 28f, true);
            T(formula.transform, "FBody", "· 省域占比 = 省域廊桥数 ÷ 2,193 × 100%\n· 样本覆盖率 = 当前样本数 ÷ 该地区廊桥数 × 100%，仅作功能测试观测\n· 演示样本 ≠ 全国全量名录；未接入标准地图前不展示行政区划底图", 15f, UiKit.Cream, 22f, 44f, 790f, 82f);
        }

        // ---------------------------------------------------------------- 营造工坊（3 个子页面）

        private void BuildWorkshopPage()
        {
            var page = NewPage("workshop");
            T(page.transform, "WTitle", "营造工坊 · 搭建挑战", 38f, UiKit.Cream, 48f, 26f, 900f, 54f, false, true);
            T(page.transform, "WSub", "按真实编木拱工序，从下拱三节苗开始，一步步搭起一座廊桥。", 16f, UiKit.Muted, 50f, 80f, 1100f, 30f);
            AddSubTabs(page, "workshop",
                new[] { "workshop_play", "workshop_manual", "workshop_record" },
                new[] { "搭建挑战", "工序手册", "挑战记录" });

            // 子页 1：搭建挑战
            var s0 = CreateSubPage(page, "workshop", "workshop_play");
            var left = UiKit.Panel(s0.transform, "WLeft", new Color(0.055f, 0.10f, 0.09f, 0.94f), true);
            TopLeft(left.gameObject, 36f, 126f, 420f, 740f);
            T(left.transform, "WStepLabel", "当前步骤", 14f, UiKit.Gold, 28f, 24f, 200f, 24f, true);
            workshopStepTitle = T(left.transform, "WStepTitle", "", 30f, UiKit.Cream, 28f, 58f, 360f, 84f, false, true);
            workshopHint = T(left.transform, "WHint", "", 18f, UiKit.Cream, 28f, 150f, 360f, 100f);
            workshopProgress = T(left.transform, "WProgress", "0 / 6", 42f, UiKit.Gold, 28f, 280f, 300f, 58f, true);
            T(left.transform, "WProgLabel", "已完成步骤", 14f, UiKit.Muted, 28f, 338f, 300f, 24f);
            workshopFeedback = T(left.transform, "WFeedback", "请从下方选择第一个构件。", 18f, UiKit.Cream, 28f, 400f, 360f, 100f);
            workshopTimerText = T(left.transform, "WTimer", "用时 00:00", 17f, UiKit.Gold, 28f, 505f, 360f, 34f, true);

            workshopRestartButton = UiKit.Button(left.transform, "WRestart", "重新挑战", UiKit.Primary, UiKit.Cream, StartWorkshopChallenge, 20f, true);
            TopLeft(workshopRestartButton.gameObject, 28f, 560f, 360f, 54f);
            var btnBackLab = UiKit.Button(left.transform, "WBackLab", "返回结构实验室", UiKit.BgPanel2, UiKit.Cream, () => ShowPage("lab"), 19f, true);
            TopLeft(btnBackLab.gameObject, 28f, 628f, 360f, 52f);

            var bottom = UiKit.Panel(s0.transform, "WOptions", new Color(0.055f, 0.10f, 0.09f, 0.9f), true);
            TopLeft(bottom.gameObject, 478f, 706f, 1406f, 220f);
            workshopOptionsPanel = bottom.gameObject;
            T(bottom.transform, "WOptTitle", "选择下一个构件", 20f, UiKit.Cream, 24f, 16f, 400f, 30f, true);

            var options = new (string id, string label)[]
            {
                ("arch_upper", "上拱 · 五节苗"),
                ("deck", "桥板 / 桥面"),
                ("roof", "屋顶"),
                ("arch_lower", "下拱 · 三节苗"),
                ("columns", "廊屋立柱"),
                ("beams", "横梁与穿插木")
            };
            for (int i = 0; i < options.Length; i++)
            {
                string id = options[i].id;
                var btn = UiKit.Button(bottom.transform, "Opt_" + id, options[i].label, new Color(0.10f, 0.19f, 0.16f, 0.96f), UiKit.Cream, () => HandleWorkshopChoice(id), 19f, true);
                int col = i % 3;
                int row = i / 3;
                TopLeft(btn.gameObject, 24f + col * 452f, 58f + row * 76f, 432f, 62f);
                workshopOptionButtons[id] = btn;
            }

            // 子页 2：工序手册
            var s1 = CreateSubPage(page, "workshop", "workshop_manual");
            var manual = UiKit.Panel(s1.transform, "ManualPanel", new Color(0.055f, 0.10f, 0.09f, 0.96f), true);
            TopLeft(manual.gameObject, 48f, 130f, 1824f, 804f);
            T(manual.transform, "MTitle", "编木拱廊桥 · 六步搭建手册", 28f, UiKit.Cream, 30f, 22f, 600f, 40f, true);
            T(manual.transform, "MSub", "对应“搭建挑战”的正确顺序：从下拱到屋顶，先承重、后围护。", 15f, UiKit.Muted, 30f, 64f, 800f, 26f);
            var manualSteps = new (string idx, string title, string part, string body)[]
            {
                ("01", "放置下拱三节苗", "arch_lower", "把下拱放在桥台之间，形成第一道拱形受力线。它是编木拱的基础层。"),
                ("02", "穿插上拱五节苗", "arch_upper", "将上拱抬起并与下拱交错穿插，节点相互挤压，使分离的杆件形成整体。"),
                ("03", "插入横梁与穿插木", "beams", "横向构件把两侧拱架连起来，保证横向稳定，并把桥面荷载分配给拱骨。"),
                ("04", "铺设桥板", "deck", "在横梁上铺设桥面板，形成行人直接接触的通行界面。"),
                ("05", "立柱建廊屋", "columns", "在桥面上立起两侧立柱，搭出廊屋骨架，为屋顶和栏杆提供支撑。"),
                ("06", "覆盖屋顶", "roof", "最后覆盖屋面，遮风避雨，保护木构主体免受日晒雨淋。")
            };
            for (int i = 0; i < manualSteps.Length; i++)
            {
                int col = i % 3, row = i / 3;
                var card = UiKit.Panel(manual.transform, "Manual_" + i, new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
                TopLeft(card.gameObject, 30f + col * 596f, 112f + row * 310f, 578f, 286f);
                T(card.transform, "Idx", manualSteps[i].idx, 34f, UiKit.Gold, 24f, 18f, 80f, 44f, true);
                T(card.transform, "Title", manualSteps[i].title, 25f, UiKit.Cream, 24f, 66f, 520f, 40f, false, true);
                T(card.transform, "Part", "对应构件：" + manualSteps[i].part, 14f, UiKit.Gold, 24f, 112f, 520f, 24f, true);
                T(card.transform, "Body", manualSteps[i].body, 16f, UiKit.Cream, 24f, 148f, 526f, 100f);
            }
            var btnToPlay = UiKit.Button(manual.transform, "BtnToPlay", "开始搭建挑战  →", UiKit.Primary, UiKit.Cream, () => ShowSubpage("workshop", "workshop_play"), 19f, true);
            TopLeft(btnToPlay.gameObject, 30f, 726f, 260f, 54f);

            // 子页 3：挑战记录
            var s2 = CreateSubPage(page, "workshop", "workshop_record");
            var rec = UiKit.Panel(s2.transform, "RecordPanel", new Color(0.055f, 0.10f, 0.09f, 0.96f), true);
            TopLeft(rec.gameObject, 48f, 130f, 1824f, 804f);
            T(rec.transform, "RTitle", "我的挑战记录", 28f, UiKit.Cream, 30f, 22f, 500f, 40f, true);
            T(rec.transform, "RSub", "记录保存在本机，关闭程序后仍会保留；按“错误次数优先、用时其次”排序。", 15f, UiKit.Muted, 30f, 64f, 800f, 26f);
            workshopRecordText = T(rec.transform, "RecordText", "", 26f, UiKit.Gold, 60f, 150f, 1400f, 180f, true);
            var tips = new (string title, string body)[]
            {
                ("先记顺序", "下拱 → 上拱 → 横梁 → 桥板 → 立柱 → 屋顶；先承重、后围护。"),
                ("再看提示", "顺序错误时左侧会给出提示，不必急着重来；错误次数会累计。"),
                ("最后求快", "熟悉顺序后，再尝试减少错误、缩短用时；完成时会自动记录最佳成绩。")
            };
            for (int i = 0; i < tips.Length; i++)
            {
                var card = UiKit.Panel(rec.transform, "Tip_" + i, new Color(0.09f, 0.18f, 0.15f, 0.95f), false);
                TopLeft(card.gameObject, 48f + i * 592f, 420f, 570f, 190f);
                T(card.transform, "Title", tips[i].title, 22f, UiKit.Cream, 24f, 20f, 400f, 34f, true);
                T(card.transform, "Body", tips[i].body, 16f, UiKit.Cream, 24f, 66f, 520f, 100f);
            }
            var btnToPlay2 = UiKit.Button(rec.transform, "BtnToPlay2", "去挑战  →", UiKit.Primary, UiKit.Cream, () => ShowSubpage("workshop", "workshop_play"), 20f, true);
            TopLeft(btnToPlay2.gameObject, 60f, 670f, 260f, 56f);
            var btnResetRec = UiKit.Button(rec.transform, "BtnResetRec", "清除本机记录", UiKit.BgPanel2, UiKit.Cream, ClearWorkshopRecord, 18f, true);
            TopLeft(btnResetRec.gameObject, 340f, 670f, 240f, 56f);
            RefreshWorkshopRecord();
        }

        // ---------------------------------------------------------------- 导航 / 模式

        private void QuitApp()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnNav(string id)
        {
            ShowPage(id);
        }

        private void ShowPage(string id)
        {
            if (!pages.ContainsKey(id)) return;
            if (currentPage == "workshop" && id != "workshop")
            {
                if (workshop != null) workshop.StopChallenge();
                workshopRunning = false;
            }

            foreach (var kv in pages) kv.Value.SetActive(kv.Key == id);
            currentPage = id;

            string navKey = id == "workshop" ? "lab" : id;
            foreach (var kv in navButtons)
            {
                var img = kv.Value.targetGraphic as Image;
                if (img != null) img.color = kv.Key == navKey ? new Color(0.18f, 0.42f, 0.37f, 0.95f) : new Color(0f, 0f, 0f, 0f);
            }

            if (subPages.ContainsKey(id) && subTabDefault.ContainsKey(id)) ShowSubpage(id, subTabDefault[id]);
            else ApplyModeForView();

            if (id == "lab")
            {
                if (labPartMap.ContainsKey(selectedLabPartId)) SelectLabPart(selectedLabPartId);
                else SelectLabPart("arch_lower");
                if (autoRotateLabel != null) autoRotateLabel.text = "自动旋转：关";
            }
            else if (id == "workshop")
            {
                StartWorkshopChallenge();
            }
            else if (id == "map")
            {
                SelectProvince(selectedProvinceName);
            }
            else if (id == "archive")
            {
                SelectArchive(selectedArchiveIndex);
            }
            else if (id == "typology")
            {
                SelectTypologyType(selectedTypologyIndex);
            }
        }

        private void ApplyModeForView()
        {
            if (currentPage == "lab") { SetMode("lab"); return; }
            if (currentPage == "workshop") { SetMode("workshop"); return; }
            string sub;
            activeSubpage.TryGetValue(currentPage, out sub);
            if (currentPage == "map" && sub == "map_hall") { SetMode("datahall"); return; }
            if (currentPage == "typology" && sub == "typo_hall") { SetMode("gallery"); return; }
            SetMode("landscape");
        }

        private void ApplyLandscapeMood()
        {
            if (world == null) return;
            if (duskMode)
            {
                RenderSettings.ambientLight = new Color(0.34f, 0.25f, 0.20f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.24f, 0.145f, 0.115f);
                RenderSettings.fogDensity = 0.014f;
                world.cam.backgroundColor = UiKit.Hex("#1B120E");
                world.keyLight.color = new Color(1f, 0.62f, 0.42f);
                world.keyLight.intensity = 1.18f;
                world.keyLight.transform.rotation = Quaternion.Euler(14f, -58f, 0f);
            }
            else
            {
                RenderSettings.ambientLight = new Color(0.28f, 0.36f, 0.34f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.10f, 0.20f, 0.18f);
                RenderSettings.fogDensity = 0.012f;
                world.cam.backgroundColor = UiKit.Hex("#0C1B18");
                world.keyLight.color = new Color(1f, 0.88f, 0.72f);
                world.keyLight.intensity = 1.35f;
                world.keyLight.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            }
            if (world.keyLight != null)
            {
                Shader.SetGlobalVector("_BridgeSunDir", -world.keyLight.transform.forward);
                Shader.SetGlobalColor("_BridgeSunColor", world.keyLight.color * world.keyLight.intensity);
                Shader.SetGlobalColor("_BridgeAmbient", RenderSettings.ambientLight);
            }
        }

        private void ToggleLandscapeMood()
        {
            duskMode = !duskMode;
            ApplyLandscapeMood();
            if (duskLabel != null) duskLabel.text = duskMode ? "切换日景" : "切换暮色";
        }

        private void SetMode(string mode)
        {
            bool changed = currentMode != mode;
            currentMode = mode;
            if (world == null) return;

            world.landscapeRoot.SetActive(mode == "landscape");
            world.labRoot.SetActive(mode == "lab");
            world.workshopRoot.SetActive(mode == "workshop");
            if (world.dataHallRoot != null) world.dataHallRoot.SetActive(mode == "datahall");
            if (world.galleryRoot != null) world.galleryRoot.SetActive(mode == "gallery");

            if (mode == "landscape")
            {
                ApplyLandscapeMood();
                if (currentPage == "home")
                    world.orbit.SetView(new Vector3(-4.2f, 2.2f, 0f), 20f, 24f, 10f, false);
                else
                    world.orbit.SetView(new Vector3(-1.2f, 2.4f, 0f), 19f, 22f, 10f, false);
                ClearHighlight();
                ClearExhibitHighlights();
            }
            else if (mode == "lab")
            {
                RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.23f);
                RenderSettings.fog = false;
                world.cam.backgroundColor = UiKit.Hex("#081310");
                world.keyLight.color = new Color(0.82f, 0.90f, 0.90f);
                world.keyLight.intensity = 0.72f;
                world.keyLight.transform.rotation = Quaternion.Euler(32f, -28f, 0f);
                world.orbit.SetView(new Vector3(0f, 2.6f, 0f), 22.5f, 18f, 9f, false);
                ClearExhibitHighlights();
                RefreshLabHighlight();
            }
            else if (mode == "workshop")
            {
                RenderSettings.ambientLight = new Color(0.30f, 0.25f, 0.20f);
                RenderSettings.fog = false;
                world.cam.backgroundColor = UiKit.Hex("#110D09");
                world.keyLight.color = new Color(1f, 0.82f, 0.62f);
                world.keyLight.intensity = 0.95f;
                world.keyLight.transform.rotation = Quaternion.Euler(34f, -30f, 0f);
                world.orbit.SetView(new Vector3(-1.1f, 1.15f, 0f), 16.8f, 16f, 12f, false);
                ClearHighlight();
                ClearExhibitHighlights();
            }
            else if (mode == "datahall")
            {
                RenderSettings.ambientLight = new Color(0.22f, 0.27f, 0.26f);
                RenderSettings.fog = false;
                world.cam.backgroundColor = UiKit.Hex("#071310");
                world.keyLight.color = new Color(0.80f, 0.88f, 0.86f);
                world.keyLight.intensity = 0.88f;
                world.keyLight.transform.rotation = Quaternion.Euler(32f, -28f, 0f);
                world.orbit.SetView(new Vector3(1.8f, 3.0f, 0f), 21.5f, 0f, 12f, false);
                if (hallAutoLabel != null) hallAutoLabel.text = "自动旋转：关";
                ClearHighlight();
                RefreshExhibitHighlights();
            }
            else if (mode == "gallery")
            {
                RenderSettings.ambientLight = new Color(0.24f, 0.24f, 0.21f);
                RenderSettings.fog = false;
                world.cam.backgroundColor = UiKit.Hex("#0A0F0D");
                world.keyLight.color = new Color(1f, 0.86f, 0.68f);
                world.keyLight.intensity = 0.78f;
                world.keyLight.transform.rotation = Quaternion.Euler(30f, -24f, 0f);
                world.orbit.SetView(new Vector3(1.55f, 1.7f, 0f), 20.0f, 0f, 10f, false);
                if (galleryAutoLabel != null) galleryAutoLabel.text = "自动旋转：关";
                ClearHighlight();
                RefreshExhibitHighlights();
            }
            if (changed) world.orbit.Snap();
            if (world.keyLight != null)
            {
                Shader.SetGlobalVector("_BridgeSunDir", -world.keyLight.transform.forward);
                Shader.SetGlobalColor("_BridgeSunColor", world.keyLight.color * world.keyLight.intensity);
                Shader.SetGlobalColor("_BridgeAmbient", RenderSettings.ambientLight);
            }
        }

        // ---------------------------------------------------------------- Lab interaction

        private void ToggleExplode()
        {
            if (world.labBridge == null || world.labBridge.explode == null) return;
            world.labBridge.explode.Toggle();
            if (explodeButton != null) UiKit.SetButtonLabel(explodeButton, world.labBridge.explode.IsExploded ? "合拢模型" : "爆炸拆解");
        }

        private void ResetLab()
        {
            if (world.labBridge != null && world.labBridge.explode != null) world.labBridge.explode.ResetAll();
            if (explodeButton != null) UiKit.SetButtonLabel(explodeButton, "爆炸拆解");
            world.orbit.SetView(new Vector3(0f, 2.6f, 0f), 22.5f, 18f, 9f, false);
        }

        private void ToggleAutoRotate()
        {
            bool next = !world.orbit.autoRotate;
            world.orbit.SetAuto(next);
            if (autoRotateLabel != null) autoRotateLabel.text = next ? "自动旋转：开" : "自动旋转：关";
        }

        private void SelectLabPart(string id)
        {
            if (!labPartMap.ContainsKey(id)) return;
            selectedLabPartId = id;
            selectedPart = labPartMap[id];
            if (labInfoTitle != null) labInfoTitle.text = selectedPart.displayName;
            if (labInfoBody != null)
            {
                labInfoBody.text =
                    "<color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold) + "><b>材料</b></color>　" + selectedPart.materialName + "\n\n" +
                    "<color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Gold) + "><b>作用</b></color>　" + selectedPart.functionText + "\n\n" +
                    selectedPart.description;
            }
            RefreshLabHighlight();
            RefreshLabButtonColors();
        }

        private void RefreshLabButtonColors()
        {
            foreach (var kv in labPartButtons)
            {
                var img = kv.Value.targetGraphic as Image;
                if (img != null) img.color = kv.Key == selectedLabPartId ? new Color(0.18f, 0.42f, 0.37f, 1f) : new Color(0.10f, 0.19f, 0.16f, 0.96f);
            }
        }

        private void RefreshLabHighlight()
        {
            if (world == null || world.labBridge == null) return;
            foreach (var p in world.labBridge.parts)
            {
                bool isSelected = p == selectedPart;
                bool isHover = p == hoveredPart;
                Color emission = isSelected ? UiKit.Gold * 0.34f : (isHover ? UiKit.Gold * 0.14f : Color.black);
                Color baseCol = isSelected ? Color.Lerp(p.baseColor, Color.white, 0.20f) : (isHover ? Color.Lerp(p.baseColor, Color.white, 0.10f) : p.baseColor);
                foreach (var r in p.GetComponentsInChildren<Renderer>())
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    if (p.preserveMaterialColors)
                    {
                        // 高精度模型保留每个构件的原材质颜色，高亮只做轻微提亮与金色自发光。
                        var mat = r.sharedMaterial;
                        Color origBase = (mat != null && mat.HasProperty("_BaseColor")) ? mat.GetColor("_BaseColor") : Color.white;
                        Color origEmission = (mat != null && mat.HasProperty("_EmissionColor")) ? mat.GetColor("_EmissionColor") : Color.black;
                        if (isSelected || isHover)
                        {
                            mpb.SetColor("_BaseColor", Color.Lerp(origBase, Color.white, isSelected ? 0.10f : 0.05f));
                            mpb.SetColor("_EmissionColor", origEmission + emission * 0.55f);
                        }
                        else
                        {
                            mpb.SetColor("_BaseColor", origBase);
                            mpb.SetColor("_EmissionColor", origEmission);
                        }
                    }
                    else
                    {
                        mpb.SetColor("_BaseColor", baseCol);
                        mpb.SetColor("_EmissionColor", emission);
                    }
                    r.SetPropertyBlock(mpb);
                }
            }
        }

        private void ClearHighlight()
        {
            if (world == null || world.labBridge == null) return;
            foreach (var p in world.labBridge.parts)
            {
                foreach (var r in p.GetComponentsInChildren<Renderer>())
                {
                    if (r == null) continue;
                    r.SetPropertyBlock(null);
                }
            }
        }

        private void RefreshExhibitHighlights()
        {
            foreach (var h in dataHallHotspots)
            {
                if (h == null) continue;
                bool selected = h.id == selectedProvinceName;
                h.ApplyState(selected, h == hoveredHotspot);
            }
            foreach (var h in galleryHotspots)
            {
                if (h == null) continue;
                bool selected = h.index == selectedTypologyIndex;
                h.ApplyState(selected, h == hoveredHotspot);
            }
        }

        private void ClearExhibitHighlights()
        {
            hoveredHotspot = null;
            foreach (var h in dataHallHotspots) if (h != null) h.ApplyState(false, false);
            foreach (var h in galleryHotspots) if (h != null) h.ApplyState(false, false);
        }

        private void ToggleExhibitAuto(TMP_Text label)
        {
            if (world == null || world.orbit == null) return;
            bool next = !world.orbit.autoRotate;
            world.orbit.SetAuto(next);
            if (label != null) label.text = next ? "自动旋转：开" : "自动旋转：关";
        }

        private void ResetDataHallView()
        {
            if (world == null || world.orbit == null) return;
            world.orbit.SetView(new Vector3(1.8f, 3.0f, 0f), 21.5f, 0f, 12f, false);
            world.orbit.Snap();
            if (hallAutoLabel != null) hallAutoLabel.text = "自动旋转：关";
            hoveredHotspot = null;
            RefreshExhibitHighlights();
        }

        private void ResetGalleryView()
        {
            if (world == null || world.orbit == null) return;
            world.orbit.SetView(new Vector3(1.55f, 1.7f, 0f), 20.0f, 0f, 10f, false);
            world.orbit.Snap();
            if (galleryAutoLabel != null) galleryAutoLabel.text = "自动旋转：关";
            hoveredHotspot = null;
            RefreshExhibitHighlights();
        }

        private void UpdateExhibitPointer()
        {
            if (world == null || world.cam == null) return;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (overUI)
            {
                if (hoveredHotspot != null)
                {
                    hoveredHotspot = null;
                    RefreshExhibitHighlights();
                }
                return;
            }
            ExhibitHotspot hitHot = null;
            Ray ray = world.cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 150f))
            {
                hitHot = hit.collider.GetComponentInParent<ExhibitHotspot>();
            }
            if (hitHot != hoveredHotspot)
            {
                hoveredHotspot = hitHot;
                RefreshExhibitHighlights();
            }
            if (hitHot != null && Input.GetMouseButtonDown(0))
            {
                if (hitHot.kind == "province") SelectProvince(hitHot.id);
                else if (hitHot.kind == "typology") SelectTypologyType(hitHot.index);
            }
        }

        // ---------------------------------------------------------------- Workshop

        private void StartWorkshopChallenge()
        {
            if (workshop == null) return;
            workshop.StartChallenge();
            workshopStartTime = Time.time;
            workshopRunTime = 0f;
            workshopRunning = true;
            if (workshopOptionsPanel != null) workshopOptionsPanel.SetActive(true);
            RefreshWorkshopUI();
            SetWorkshopFeedback("请从下方选择第一个构件。", UiKit.Cream);
            if (workshopTimerText != null) workshopTimerText.text = "用时 00:00 · 错误 0 次";
        }

        private void HandleWorkshopChoice(string id)
        {
            if (workshop == null) return;
            var result = workshop.Submit(id);
            RefreshWorkshopUI();
            if (result.completed && result.correct)
            {
                FinishWorkshop(result.message);
                return;
            }
            SetWorkshopFeedback(result.message, result.correct ? UiKit.Gold : UiKit.Coral);
        }

        private void FinishWorkshop(string baseMessage)
        {
            workshopRunning = false;
            workshopRunTime = Mathf.Max(0f, Time.time - workshopStartTime);
            int mistakes = workshop.Mistakes;
            float bestTime = PlayerPrefs.GetFloat("bv_best_time", 99999f);
            int bestMistakes = PlayerPrefs.GetInt("bv_best_mistakes", 999);
            bool isBest = !PlayerPrefs.HasKey("bv_best_time") || mistakes < bestMistakes || (mistakes == bestMistakes && workshopRunTime < bestTime);
            if (isBest)
            {
                PlayerPrefs.SetInt("bv_best_mistakes", mistakes);
                PlayerPrefs.SetFloat("bv_best_time", workshopRunTime);
                PlayerPrefs.Save();
            }
            string msg = baseMessage + " · 用时 " + FormatTime(workshopRunTime) + "\n" + (isBest ? "新纪录！可点击“重新挑战”刷新成绩。" : "可点击“重新挑战”再来一次。");
            SetWorkshopFeedback(msg, UiKit.Gold);
            if (workshopTimerText != null) workshopTimerText.text = "用时 " + FormatTime(workshopRunTime) + " · 错误 " + mistakes + " 次";
            if (workshopOptionsPanel != null) workshopOptionsPanel.SetActive(false);
            RefreshWorkshopRecord();
        }

        private void RefreshWorkshopUI()
        {
            if (workshop == null) return;
            if (workshopStepTitle != null) workshopStepTitle.text = workshop.CurrentTitle;
            if (workshopHint != null) workshopHint.text = workshop.CurrentHint;
            if (workshopProgress != null) workshopProgress.text = workshop.Progress + " / " + workshop.TotalSteps;
        }

        private void SetWorkshopFeedback(string msg, Color color)
        {
            if (workshopFeedback != null)
            {
                workshopFeedback.text = msg;
                workshopFeedback.color = color;
            }
        }

        private void RefreshWorkshopRecord()
        {
            if (workshopRecordText == null) return;
            if (!PlayerPrefs.HasKey("bv_best_time"))
            {
                workshopRecordText.text = "还没有完成记录。\n\n去“搭建挑战”按六步顺序搭起一座廊桥，完成时会自动记录最佳成绩。";
                return;
            }
            int m = PlayerPrefs.GetInt("bv_best_mistakes", 0);
            float t = PlayerPrefs.GetFloat("bv_best_time", 0f);
            workshopRecordText.text = "最佳纪录\n错误 " + m + " 次　·　用时 " + FormatTime(t) + "\n\n" + (m == 0 ? "零失误完成！你已经掌握了编木拱廊桥的搭建顺序。" : "还可以继续挑战：试着把错误次数降到 0。");
        }

        private void ClearWorkshopRecord()
        {
            PlayerPrefs.DeleteKey("bv_best_mistakes");
            PlayerPrefs.DeleteKey("bv_best_time");
            PlayerPrefs.Save();
            RefreshWorkshopRecord();
        }

        private static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        private void UpdateWorkshopTimer()
        {
            if (workshop == null || !workshopRunning || workshop.Completed || !workshop.Active) return;
            workshopRunTime = Mathf.Max(0f, Time.time - workshopStartTime);
            if (workshopTimerText != null) workshopTimerText.text = "用时 " + FormatTime(workshopRunTime) + " · 错误 " + workshop.Mistakes + " 次";
        }

        private void Update()
        {
            if (world == null) return;
            UpdateWorkshopTimer();
            if (currentMode == "datahall" || currentMode == "gallery")
            {
                UpdateExhibitPointer();
                return;
            }
            if (currentMode != "lab" || world.labBridge == null) return;

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (overUI)
            {
                if (hoveredPart != null) { hoveredPart = null; RefreshLabHighlight(); }
                return;
            }

            Ray ray = world.cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            BridgePart hitPart = null;
            if (Physics.Raycast(ray, out hit, 120f))
            {
                var p = hit.collider.GetComponentInParent<BridgePart>();
                if (p != null && p.transform.IsChildOf(world.labBridge.root.transform)) hitPart = p;
            }

            if (hitPart != hoveredPart)
            {
                hoveredPart = hitPart;
                RefreshLabHighlight();
            }
            if (Input.GetMouseButtonDown(0) && hitPart != null)
            {
                SelectLabPart(hitPart.partId);
            }
        }
    }
}