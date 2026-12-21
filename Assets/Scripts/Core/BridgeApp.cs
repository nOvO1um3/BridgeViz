using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BridgeViz
{
    public class BridgeApp : MonoBehaviour
    {
        private WorldBundle world;
        private Canvas canvas;
        private RectTransform pagesRoot;
        private readonly Dictionary<string, GameObject> pages = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> labPartButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, BridgePart> labPartMap = new Dictionary<string, BridgePart>();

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
        private TMP_Text archiveName, archiveMeta, archiveDesc, archiveSource, archiveCompare;

        private TMP_Text workshopStepTitle, workshopHint, workshopProgress, workshopFeedback;
        private Button workshopRestartButton;
        private readonly Dictionary<string, Button> workshopOptionButtons = new Dictionary<string, Button>();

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

            BuildUI();
            ShowPage("home");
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

        private void AddPageDim(GameObject page, float alpha = 0.94f)
        {
            var dim = UiKit.RawRect(page.transform, "PageDim", new Color(0.025f, 0.06f, 0.05f, alpha), false);
            UiKit.Stretch(dim.gameObject);
        }

        private void PageHeader(GameObject page, string title, string subtitle)
        {
            T(page.transform, "Title", title, 38f, UiKit.Cream, 48f, 26f, 1000f, 54f, false, true);
            T(page.transform, "Subtitle", subtitle, 16f, UiKit.Muted, 50f, 80f, 1500f, 30f);
        }

        private void BuildHomePage()
        {
            var page = NewPage("home");
            var panel = UiKit.Panel(page.transform, "HeroPanel", new Color(0.055f, 0.11f, 0.093f, 0.86f), true);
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

            var credit = UiKit.Panel(page.transform, "HomeCredit", new Color(0.04f, 0.08f, 0.07f, 0.78f), false);
            TopRight(credit.gameObject, 36f, 36f, 560f, 54f);
            var ct = UiKit.Label(credit.transform, "CreditText", "数据地图底图将在正式版接入自然资源部标准地图并标注审图号", 14f, UiKit.Muted, false, false, TextAlignmentOptions.Center);
            UiKit.Stretch(ct.gameObject, 16f, 0f, 16f, 0f);
        }

        private void MakeStatCard(Transform parent, float x, float y, string number, string label)
        {
            var card = UiKit.Panel(parent, "Stat_" + label, new Color(0.11f, 0.21f, 0.18f, 0.96f), false);
            TopLeft(card.gameObject, x, y, 204f, 126f);
            T(card.transform, "Num", number, 38f, UiKit.Gold, 18f, 16f, 172f, 52f, true);
            T(card.transform, "Label", label, 16f, UiKit.Muted, 18f, 72f, 176f, 36f);
        }

        private void BuildMapPage()
        {
            var page = NewPage("map");
            AddPageDim(page);
            PageHeader(page, "数据地图 · 全国分布", "全国 2,193 座廊桥分布在 15 个省区；福建、湖南、浙江三省占已知汇总的多数。");

            // Left: ranking bars
            var left = UiKit.Panel(page.transform, "RankPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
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

            // Right: vertical bars + detail
            var right = UiKit.Panel(page.transform, "MapRight", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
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
        }

        private void SelectProvince(string province)
        {
            if (mapDetailText == null) return;
            if (province == "全部")
            {
                mapDetailText.text = "<b>全国汇总</b>　2,193 座廊桥 · 15 个省区\n福建 547 座、湖南 516 座、浙江 296 座；修缮工程 177 项、投入 1.9 亿元。";
                return;
            }
            if (province == "其他 12 省区")
            {
                mapDetailText.text = "<b>其他 12 省区</b>　合计 834 座\n公开报道未单列其余省区具体数量，系统不做推测，正式版将以官方全量名录补全。";
                return;
            }
            var list = BridgeRepository.ByProvince(province);
            string names = list.Count > 0 ? string.Join("、", list.Select(b => b.name)) : "样本库暂无该省记录";
            mapDetailText.text = "<b>" + province + "</b>　" + (province == "福建" ? "547" : province == "湖南" ? "516" : "296") + " 座（全国汇总）\n演示样本：" + names + "。点击“代表档案”可查看详情。";
        }

        private void BuildTypologyPage()
        {
            var page = NewPage("typology");
            AddPageDim(page);
            PageHeader(page, "廊桥图鉴 · 知识可视化", "从桥型、年代到营造工序，把“桥上有屋”的知识拆成可读的卡片与时间线。");
            var btn = UiKit.Button(page.transform, "GoLab", "进入结构实验室  →", UiKit.Primary, UiKit.Cream, () => ShowPage("lab"), 20f, true);
            TopRight(btn.gameObject, 48f, 42f, 270f, 52f);

            var types = new (string title, string tag, string desc, string rep)[]
            {
                ("木拱廊桥", "闽浙山区代表", "用短木与长木交错编成拱架，桥上建廊屋遮风避雨，是浙南、闽东北最具辨识度的廊桥形制。", "代表：万安桥、北涧桥、溪东桥"),
                ("风雨桥", "侗族公共空间", "桥、廊、亭、塔结合，既是跨溪通道，也是村寨集会、休憩与仪式的公共空间。", "代表：程阳永济桥、地坪风雨桥"),
                ("石拱廊桥", "石构 + 廊屋", "以石拱为承重主体，上覆木构廊屋，常见于山地溪流与古道要冲。", "正式版将补充代表桥与结构拆解"),
                ("平廊桥", "梁桥 + 廊屋", "以石梁或木梁为桥面承重，廊屋覆盖其上，结构简洁，分布广泛。", "正式版将补充样本与对比")
            };
            for (int i = 0; i < types.Length; i++)
            {
                var card = UiKit.Panel(page.transform, "Type_" + i, new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
                TopLeft(card.gameObject, 48f + i * 462f, 130f, 438f, 224f);
                T(card.transform, "Tag", types[i].tag, 14f, UiKit.Gold, 24f, 20f, 390f, 24f, true);
                T(card.transform, "Title", types[i].title, 30f, UiKit.Cream, 24f, 50f, 390f, 42f, false, true);
                T(card.transform, "Desc", types[i].desc, 16f, UiKit.Cream, 24f, 102f, 390f, 76f);
                T(card.transform, "Rep", types[i].rep, 14f, UiKit.Muted, 24f, 184f, 390f, 24f);
            }

            // Timeline
            var tl = UiKit.Panel(page.transform, "TimelinePanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(tl.gameObject, 48f, 378f, 1824f, 142f);
            T(tl.transform, "TLTitle", "年代演变", 24f, UiKit.Cream, 28f, 18f, 200f, 34f, true);
            var line = UiKit.RawRect(tl.transform, "TLLine", new Color(0.85f, 0.70f, 0.35f, 0.35f));
            TopLeft(line.gameObject, 54f, 92f, 1710f, 2f);
            string[] eras = { "唐", "宋", "元", "明", "清", "近现代" };
            for (int i = 0; i < eras.Length; i++)
            {
                float x = 120f + i * 292f;
                var dot = UiKit.Panel(tl.transform, "Dot_" + i, i == 1 || i == 4 ? UiKit.Gold : UiKit.Primary, false);
                TopLeft(dot.gameObject, x, 82f, 22f, 22f);
                T(tl.transform, "Era_" + i, eras[i], 20f, UiKit.Cream, x - 26f, 46f, 90f, 30f, true, false, TextAlignmentOptions.Center);
                int sampleCount = BridgeRepository.Bridges.Count(b => b.era == eras[i]);
                T(tl.transform, "EraCount_" + i, "样本 " + sampleCount, 13f, UiKit.Muted, x - 40f, 108f, 120f, 22f, false, false, TextAlignmentOptions.Center);
            }

            // Craft steps
            var craft = UiKit.Panel(page.transform, "CraftPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(craft.gameObject, 48f, 546f, 1824f, 388f);
            T(craft.transform, "CraftTitle", "营造技艺流程", 24f, UiKit.Cream, 28f, 18f, 300f, 34f, true);
            T(craft.transform, "CraftSub", "选木 → 编拱 → 架桥 → 铺面 → 建廊", 15f, UiKit.Muted, 236f, 25f, 500f, 26f);
            var steps = BridgeRepository.CraftSteps;
            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var card = UiKit.Panel(craft.transform, "Step_" + i, new Color(0.09f, 0.18f, 0.15f, 0.96f), false);
                TopLeft(card.gameObject, 28f + i * 356f, 76f, 336f, 280f);
                T(card.transform, "Index", step.index, 34f, UiKit.Gold, 22f, 16f, 80f, 44f, true);
                T(card.transform, "Title", step.title, 28f, UiKit.Cream, 22f, 64f, 280f, 42f, false, true);
                T(card.transform, "Sub", step.subtitle, 15f, UiKit.Gold, 22f, 108f, 290f, 24f, true);
                T(card.transform, "Desc", step.description, 16f, UiKit.Cream, 22f, 146f, 292f, 118f);
            }
        }

        private void BuildLabPage()
        {
            var page = NewPage("lab");
            T(page.transform, "LabTitle", "结构实验室 · 3D 模型交互", 38f, UiKit.Cream, 48f, 26f, 900f, 54f, false, true);
            T(page.transform, "LabSub", "拆开一座廊桥，看三节苗与五节苗如何互相咬合。", 16f, UiKit.Muted, 50f, 80f, 1000f, 30f);

            var left = UiKit.Panel(page.transform, "PartPanel", new Color(0.055f, 0.10f, 0.09f, 0.93f), true);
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

            var info = UiKit.Panel(page.transform, "InfoPanel", new Color(0.055f, 0.10f, 0.09f, 0.94f), true);
            TopRight(info.gameObject, 36f, 126f, 400f, 500f);
            T(info.transform, "InfoTag", "构件档案", 14f, UiKit.Gold, 26f, 22f, 200f, 24f, true);
            labInfoTitle = T(info.transform, "InfoTitle", "", 28f, UiKit.Cream, 26f, 54f, 350f, 76f, false, true);
            labInfoBody = T(info.transform, "InfoBody", "", 17f, UiKit.Cream, 26f, 140f, 348f, 320f);

            var hint = UiKit.Panel(page.transform, "LabHint", new Color(0.03f, 0.06f, 0.055f, 0.78f), false);
            TopRight(hint.gameObject, 36f, 642f, 400f, 72f);
            var ht = UiKit.Label(hint.transform, "HintText", "右键拖动旋转  ·  滚轮缩放\n左键点击构件查看说明", 14f, UiKit.Muted, false, false, TextAlignmentOptions.Center);
            UiKit.Stretch(ht.gameObject, 10f, 6f, 10f, 6f);
        }

        private void BuildArchivePage()
        {
            var page = NewPage("archive");
            AddPageDim(page);
            PageHeader(page, "代表廊桥档案", "公开样本库 · 当前为 8 条演示样本，正式版扩充至 80—120 条并逐条核验来源。");
            archiveList.Clear();
            archiveList.AddRange(BridgeRepository.Bridges);

            var left = UiKit.Panel(page.transform, "ArchiveList", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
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

            var right = UiKit.Panel(page.transform, "ArchiveDetail", new Color(0.055f, 0.11f, 0.093f, 0.94f), true);
            TopLeft(right.gameObject, 680f, 130f, 1192f, 804f);
            T(right.transform, "DetailTag", "单桥档案", 14f, UiKit.Gold, 40f, 30f, 200f, 24f, true);
            archiveName = T(right.transform, "ArchiveName", "", 46f, UiKit.Cream, 40f, 62f, 900f, 64f, false, true);
            archiveMeta = T(right.transform, "ArchiveMeta", "", 19f, UiKit.Gold, 42f, 138f, 1000f, 34f, true);
            archiveDesc = T(right.transform, "ArchiveDesc", "", 20f, UiKit.Cream, 42f, 200f, 1080f, 120f);
            archiveSource = T(right.transform, "ArchiveSource", "", 14f, UiKit.Muted, 42f, 340f, 1080f, 30f);

            var cmpPanel = UiKit.Panel(right.transform, "ComparePanel", new Color(0.09f, 0.18f, 0.15f, 0.96f), false);
            TopLeft(cmpPanel.gameObject, 40f, 400f, 1110f, 170f);
            T(cmpPanel.transform, "CmpTitle", "双桥对比", 20f, UiKit.Cream, 24f, 18f, 240f, 30f, true);
            archiveCompare = T(cmpPanel.transform, "CmpText", "点击下方按钮，与名录中的下一座廊桥对比。", 17f, UiKit.Cream, 24f, 58f, 1050f, 96f);

            var btnCmp = UiKit.Button(right.transform, "BtnCompare", "与下一座对比", UiKit.Primary, UiKit.Cream, CompareNextBridge, 19f, true);
            TopLeft(btnCmp.gameObject, 40f, 610f, 240f, 52f);
            var btnGoLab = UiKit.Button(right.transform, "BtnGoLab", "去结构实验室看桥  →", UiKit.Wood, UiKit.Cream, () => ShowPage("lab"), 19f, true);
            TopLeft(btnGoLab.gameObject, 300f, 610f, 280f, 52f);

            SelectArchive(0);
        }

        private void SelectArchive(int index)
        {
            if (index < 0 || index >= archiveList.Count) return;
            selectedArchiveIndex = index;
            var b = archiveList[index];
            if (archiveName != null) archiveName.text = b.name;
            if (archiveMeta != null) archiveMeta.text = b.province + " · " + b.city + "　|　" + b.era + "（约 " + b.startYear + " 年）　|　" + b.bridgeType + "　|　" + b.protectionLevel;
            if (archiveDesc != null) archiveDesc.text = b.description + "\n\n长度约 " + b.length.ToString("0.#") + " m　·　跨度约 " + b.span.ToString("0.#") + " m";
            if (archiveSource != null) archiveSource.text = "资料来源：" + b.source;
            if (archiveCompare != null) archiveCompare.text = "点击下方按钮，与名录中的下一座廊桥对比。";
            for (int i = 0; i < archiveButtons.Count; i++)
            {
                var img = archiveButtons[i].targetGraphic as Image;
                if (img != null) img.color = i == index ? new Color(0.18f, 0.42f, 0.37f, 1f) : new Color(0.09f, 0.17f, 0.145f, 0.96f);
            }
        }

        private void CompareNextBridge()
        {
            if (archiveList.Count == 0) return;
            var a = archiveList[selectedArchiveIndex];
            var b = archiveList[(selectedArchiveIndex + 1) % archiveList.Count];
            if (archiveCompare != null)
            {
                archiveCompare.text =
                    "<b>" + a.name + "</b>（" + a.province + " · " + a.era + "）　vs　<b>" + b.name + "</b>（" + b.province + " · " + b.era + "）\n" +
                    "桥型：" + a.bridgeType + " / " + b.bridgeType + "　　" +
                    "长度：约 " + a.length.ToString("0.#") + " m / " + b.length.ToString("0.#") + " m　　" +
                    "跨度：约 " + a.span.ToString("0.#") + " m / " + b.span.ToString("0.#") + " m\n" +
                    "保护级别：" + a.protectionLevel + " / " + b.protectionLevel;
            }
        }

        private void BuildStoryPage()
        {
            var page = NewPage("story");
            AddPageDim(page);
            PageHeader(page, "数据故事 · 结论", "把数据放回山水与木构之中：廊桥为什么集中在闽浙湘，保护行动又走到了哪一步。");

            var cards = new (string title, string body)[]
            {
                ("01  三省占六成", "福建 547 座、湖南 516 座、浙江 296 座，合计 1,359 座，占全国 2,193 座的 62.0%。廊桥的分布与闽浙湘山区的溪流、古道、木构匠作传统高度相关。"),
                ("02  木拱是地域名片", "木拱廊桥以编木拱为核心结构，三节苗与五节苗交错形成互承体系，是浙南、闽东北山地聚落最具辨识度的桥梁形制。"),
                ("03  保护从普查走向精细", "三年行动完成 2,193 座基础信息采集与图像收录，767 座详细测绘、247 座精细化测绘、198 座全景影像留存，并实施修缮工程 177 项、投入 1.9 亿元。")
            };
            for (int i = 0; i < cards.Length; i++)
            {
                var card = UiKit.Panel(page.transform, "Insight_" + i, new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
                TopLeft(card.gameObject, 48f + i * 614f, 130f, 590f, 196f);
                T(card.transform, "Title", cards[i].title, 26f, UiKit.Gold, 26f, 24f, 520f, 40f, false, true);
                T(card.transform, "Body", cards[i].body, 17f, UiKit.Cream, 26f, 78f, 536f, 104f);
            }

            var prog = UiKit.Panel(page.transform, "ProgressPanel", new Color(0.055f, 0.11f, 0.093f, 0.94f), false);
            TopLeft(prog.gameObject, 48f, 348f, 1824f, 370f);
            T(prog.transform, "ProgTitle", "保护行动进度", 26f, UiKit.Cream, 30f, 22f, 300f, 38f, true);
            T(prog.transform, "ProgSub", "公开汇总口径，进度条以全国 2,193 座为基数", 14f, UiKit.Muted, 30f, 60f, 600f, 24f);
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
                float y = 104f + i * 50f;
                T(prog.transform, "RLabel_" + i, rows[i].label, 18f, UiKit.Cream, 32f, y, 300f, 28f, true);
                var track = UiKit.RawRect(prog.transform, "RTrack_" + i, new Color(1f, 1f, 1f, 0.075f));
                TopLeft(track.gameObject, 340f, y + 7f, 1080f, 16f);
                float ratio = Mathf.Clamp01(rows[i].value / (float)BridgeRepository.TotalBridges);
                var fill = UiKit.Panel(prog.transform, "RFill_" + i, i == 0 ? UiKit.Gold : UiKit.Primary, false);
                TopLeft(fill.gameObject, 340f, y + 7f, Mathf.Max(10f, 1080f * ratio), 16f);
                T(prog.transform, "RValue_" + i, rows[i].valueText, 17f, UiKit.Gold, 1450f, y, 340f, 28f, true);
            }

            var note = UiKit.Panel(page.transform, "DataNote", new Color(0.11f, 0.18f, 0.15f, 0.9f), false);
            TopLeft(note.gameObject, 48f, 738f, 1824f, 196f);
            T(note.transform, "NoteTitle", "数据说明与局限", 22f, UiKit.Gold, 28f, 20f, 400f, 32f, true);
            T(note.transform, "NoteBody", "宏观汇总（2,193 座、15 省区、福建 547 / 湖南 516 / 浙江 296、修缮 177 项、1.9 亿元、测绘 767 座、精细化 247 座、全景 198 座）来自廊桥保护三年行动的公开成果报道。\n单体档案为 8 条公开资料整理的演示样本，用于验证系统功能与视觉；正式提交前将扩充至 80—120 条并逐条核验。系统不将样本库等同于全国全量名录。", 16f, UiKit.Cream, 28f, 62f, 1760f, 116f);
            var btn = UiKit.Button(page.transform, "BackHome", "回到总览", UiKit.Primary, UiKit.Cream, () => ShowPage("home"), 18f, true);
            TopRight(btn.gameObject, 48f, 42f, 190f, 48f);
        }

        private void BuildWorkshopPage()
        {
            var page = NewPage("workshop");
            T(page.transform, "WTitle", "营造工坊 · 搭建挑战", 38f, UiKit.Cream, 48f, 26f, 900f, 54f, false, true);
            T(page.transform, "WSub", "按真实编木拱工序，从下拱三节苗开始，一步步搭起一座廊桥。", 16f, UiKit.Muted, 50f, 80f, 1100f, 30f);

            var left = UiKit.Panel(page.transform, "WLeft", new Color(0.055f, 0.10f, 0.09f, 0.94f), true);
            TopLeft(left.gameObject, 36f, 126f, 420f, 740f);
            T(left.transform, "WStepLabel", "当前步骤", 14f, UiKit.Gold, 28f, 24f, 200f, 24f, true);
            workshopStepTitle = T(left.transform, "WStepTitle", "", 30f, UiKit.Cream, 28f, 58f, 360f, 84f, false, true);
            workshopHint = T(left.transform, "WHint", "", 18f, UiKit.Cream, 28f, 150f, 360f, 100f);
            workshopProgress = T(left.transform, "WProgress", "0 / 6", 42f, UiKit.Gold, 28f, 280f, 300f, 58f, true);
            T(left.transform, "WProgLabel", "已完成步骤", 14f, UiKit.Muted, 28f, 338f, 300f, 24f);
            workshopFeedback = T(left.transform, "WFeedback", "请从下方选择第一个构件。", 18f, UiKit.Cream, 28f, 400f, 360f, 100f);

            workshopRestartButton = UiKit.Button(left.transform, "WRestart", "重新挑战", UiKit.Primary, UiKit.Cream, StartWorkshopChallenge, 20f, true);
            TopLeft(workshopRestartButton.gameObject, 28f, 560f, 360f, 54f);
            var btnBackLab = UiKit.Button(left.transform, "WBackLab", "返回结构实验室", UiKit.BgPanel2, UiKit.Cream, () => ShowPage("lab"), 19f, true);
            TopLeft(btnBackLab.gameObject, 28f, 628f, 360f, 52f);

            var bottom = UiKit.Panel(page.transform, "WOptions", new Color(0.055f, 0.10f, 0.09f, 0.9f), true);
            TopLeft(bottom.gameObject, 478f, 706f, 1406f, 220f);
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
        }

        // ---------------------------------------------------------------- Navigation / modes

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
            if (id == "lab") ShowPage("lab");
            else ShowPage(id);
        }

        private void ShowPage(string id)
        {
            if (!pages.ContainsKey(id)) return;
            if (currentPage == "workshop" && id != "workshop" && workshop != null) workshop.StopChallenge();

            foreach (var kv in pages) kv.Value.SetActive(kv.Key == id);
            currentPage = id;

            string navKey = id == "workshop" ? "lab" : id;
            foreach (var kv in navButtons)
            {
                var img = kv.Value.targetGraphic as Image;
                if (img != null) img.color = kv.Key == navKey ? new Color(0.18f, 0.42f, 0.37f, 0.95f) : new Color(0f, 0f, 0f, 0f);
            }

            if (id == "lab" || id == "workshop") SetMode(id);
            else SetMode("landscape");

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
                SelectProvince("福建");
            }
            else if (id == "archive")
            {
                SelectArchive(selectedArchiveIndex);
            }
        }

        private void SetMode(string mode)
        {
            bool changed = currentMode != mode;
            currentMode = mode;
            if (world == null) return;

            world.landscapeRoot.SetActive(mode == "landscape");
            world.labRoot.SetActive(mode == "lab");
            world.workshopRoot.SetActive(mode == "workshop");

            if (mode == "landscape")
            {
                RenderSettings.ambientLight = new Color(0.28f, 0.36f, 0.34f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.10f, 0.20f, 0.18f);
                RenderSettings.fogDensity = 0.012f;
                world.cam.backgroundColor = UiKit.Hex("#0C1B18");
                world.keyLight.color = new Color(1f, 0.88f, 0.72f);
                world.keyLight.intensity = 1.35f;
                if (currentPage == "home")
                    world.orbit.SetView(new Vector3(-4.2f, 2.2f, 0f), 20f, 24f, 10f, true);
                else
                    world.orbit.SetView(new Vector3(-1.2f, 2.4f, 0f), 19f, 22f, 10f, true);
                ClearHighlight();
            }
            else if (mode == "lab")
            {
                RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.23f);
                RenderSettings.fog = false;
                world.cam.backgroundColor = UiKit.Hex("#081310");
                world.keyLight.color = new Color(0.82f, 0.90f, 0.90f);
                world.keyLight.intensity = 0.72f;
                world.orbit.SetView(new Vector3(0f, 2.6f, 0f), 22.5f, 18f, 9f, false);
                RefreshLabHighlight();
            }
            else if (mode == "workshop")
            {
                RenderSettings.ambientLight = new Color(0.30f, 0.25f, 0.20f);
                RenderSettings.fog = false;
                world.cam.backgroundColor = UiKit.Hex("#110D09");
                world.keyLight.color = new Color(1f, 0.82f, 0.62f);
                world.keyLight.intensity = 0.95f;
                world.orbit.SetView(new Vector3(-1.4f, 2.2f, 0f), 16.5f, 16f, 12f, false);
                ClearHighlight();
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
                Color emission = isSelected ? UiKit.Gold * 0.55f : (isHover ? UiKit.Gold * 0.22f : Color.black);
                Color baseCol = isSelected ? Color.Lerp(p.baseColor, Color.white, 0.20f) : (isHover ? Color.Lerp(p.baseColor, Color.white, 0.10f) : p.baseColor);
                foreach (var r in p.GetComponentsInChildren<Renderer>())
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", baseCol);
                    mpb.SetColor("_EmissionColor", emission);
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

        private void Update()
        {
            if (world == null) return;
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

        // ---------------------------------------------------------------- Workshop

        private void StartWorkshopChallenge()
        {
            if (workshop == null) return;
            workshop.StartChallenge();
            RefreshWorkshopUI();
            SetWorkshopFeedback("请从下方选择第一个构件。", UiKit.Cream);
        }

        private void HandleWorkshopChoice(string id)
        {
            if (workshop == null) return;
            var result = workshop.Submit(id);
            RefreshWorkshopUI();
            SetWorkshopFeedback(result.message, result.correct ? UiKit.Gold : UiKit.Coral);
            if (result.completed)
            {
                SetWorkshopFeedback(result.correct ? "搭建完成！错误 " + workshop.Mistakes + " 次。点击“重新挑战”再来一次。" : result.message, UiKit.Gold);
            }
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
    }
}