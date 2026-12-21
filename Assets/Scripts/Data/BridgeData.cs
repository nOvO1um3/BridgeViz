using System;
using System.Collections.Generic;
using System.Linq;

namespace BridgeViz
{
    [Serializable]
    public class BridgeRecord
    {
        public string id;
        public string name;
        public string province;
        public string city;
        public string bridgeType;
        public string protectionLevel;
        public string era;
        public int startYear;
        public float length;
        public float span;
        public float lng;
        public float lat;
        public string description;
        public string source;
    }

    public class ProvinceStat
    {
        public string name;
        public int count;
        public bool aggregate;
    }

    public class CraftStep
    {
        public string index;
        public string title;
        public string subtitle;
        public string description;
    }

    /// <summary>
    /// 数据仓库：宏观数据来自廊桥保护三年行动公开汇总；单体廊桥为公开资料整理的“演示样本”，
    /// 用于系统功能与视觉验证，正式提交前需逐条核验来源与数值。
    /// </summary>
    public static class BridgeRepository
    {
        public const int TotalBridges = 2193;
        public const int TotalProvinces = 15;
        public const int RenovationProjects = 177;
        public const float InvestmentYi = 1.9f;
        public const int Surveyed = 767;
        public const int DetailedSurveyed = 247;
        public const int Panorama = 198;

        private static List<ProvinceStat> provinceStats;
        private static List<BridgeRecord> bridges;

        public static List<ProvinceStat> ProvinceStats
        {
            get
            {
                if (provinceStats == null)
                {
                    provinceStats = new List<ProvinceStat>
                    {
                        new ProvinceStat { name = "福建", count = 547 },
                        new ProvinceStat { name = "湖南", count = 516 },
                        new ProvinceStat { name = "浙江", count = 296 },
                        new ProvinceStat { name = "其他 12 省区", count = TotalBridges - 547 - 516 - 296, aggregate = true }
                    };
                }
                return provinceStats;
            }
        }

        public static List<BridgeRecord> Bridges
        {
            get
            {
                if (bridges == null)
                {
                    bridges = BuildSampleBridges();
                }
                return bridges;
            }
        }

        public static List<CraftStep> CraftSteps => new List<CraftStep>
        {
            new CraftStep { index = "01", title = "选木", subtitle = "择材 · 阴干", description = "选取杉木等耐腐木材，控制含水率与弯曲度，为拱骨与立柱备料。" },
            new CraftStep { index = "02", title = "编拱", subtitle = "三节苗 / 五节苗", description = "短木与长木交错穿插，形成互承的编木拱系统，把竖向荷载转化为相互挤压。" },
            new CraftStep { index = "03", title = "架桥", subtitle = "落架 · 合龙", description = "在临时支架上完成拱骨拼装，调整矢高与节点，使木拱形成整体受力。" },
            new CraftStep { index = "04", title = "铺面", subtitle = "桥板 · 横梁", description = "铺设横梁与桥面板，把桥面荷载传递到拱骨与桥台。" },
            new CraftStep { index = "05", title = "建廊", subtitle = "立柱 · 覆顶", description = "立柱架梁、覆盖屋顶，形成遮风避雨的廊屋空间，同时保护木构主体。" }
        };

        private static List<BridgeRecord> BuildSampleBridges()
        {
            const string note = "公开资料整理（演示样本，正式提交前需逐条核验）";
            return new List<BridgeRecord>
            {
                new BridgeRecord
                {
                    id = "B001", name = "万安桥", province = "福建", city = "宁德", bridgeType = "木拱廊桥",
                    protectionLevel = "全国重点文物保护单位", era = "宋", startYear = 1090,
                    length = 98f, span = 19f, lng = 118.98f, lat = 27.05f,
                    description = "闽东北木拱廊桥的代表之一，多跨木拱与廊屋结合，是山地聚落跨越溪流的重要公共空间。",
                    source = note
                },
                new BridgeRecord
                {
                    id = "B002", name = "北涧桥", province = "浙江", city = "温州", bridgeType = "木拱廊桥",
                    protectionLevel = "全国重点文物保护单位", era = "清", startYear = 1674,
                    length = 51.7f, span = 29f, lng = 119.72f, lat = 27.47f,
                    description = "位于泰顺泗溪，桥屋与溪水、古树共同构成典型的浙南廊桥景观。",
                    source = note
                },
                new BridgeRecord
                {
                    id = "B003", name = "溪东桥", province = "浙江", city = "温州", bridgeType = "木拱廊桥",
                    protectionLevel = "全国重点文物保护单位", era = "明", startYear = 1570,
                    length = 42f, span = 25f, lng = 119.72f, lat = 27.48f,
                    description = "与北涧桥并称“姐妹桥”，体现编木拱结构与廊屋构造的成熟做法。",
                    source = note
                },
                new BridgeRecord
                {
                    id = "B004", name = "如龙桥", province = "浙江", city = "丽水", bridgeType = "木拱廊桥",
                    protectionLevel = "全国重点文物保护单位", era = "明", startYear = 1625,
                    length = 28f, span = 19f, lng = 119.06f, lat = 27.62f,
                    description = "位于庆元月山，桥、庙、村结合，是浙南木拱廊桥的重要实例。",
                    source = note
                },
                new BridgeRecord
                {
                    id = "B005", name = "三条桥", province = "浙江", city = "温州", bridgeType = "木拱廊桥",
                    protectionLevel = "全国重点文物保护单位", era = "宋", startYear = 1131,
                    length = 32f, span = 22f, lng = 119.80f, lat = 27.42f,
                    description = "浙南早期木拱廊桥实例之一，桥址位于溪流峡谷之间，结构简洁。",
                    source = note
                },
                new BridgeRecord
                {
                    id = "B006", name = "程阳永济桥", province = "广西", city = "柳州", bridgeType = "风雨桥",
                    protectionLevel = "全国重点文物保护单位", era = "近现代", startYear = 1912,
                    length = 64.4f, span = 20f, lng = 109.64f, lat = 25.75f,
                    description = "侗族风雨桥的代表，桥、廊、亭、塔结合，是村寨公共生活与仪式空间。",
                    source = note
                },
                new BridgeRecord
                {
                    id = "B007", name = "地坪风雨桥", province = "贵州", city = "黔东南", bridgeType = "风雨桥",
                    protectionLevel = "全国重点文物保护单位", era = "清", startYear = 1890,
                    length = 56f, span = 18f, lng = 109.17f, lat = 26.02f,
                    description = "侗族风雨桥代表之一，木构廊屋与鼓楼式桥亭相结合，体现民族营造技艺。",
                    source = note
                },
                new BridgeRecord
                {
                    id = "B008", name = "千乘桥", province = "福建", city = "宁德", bridgeType = "木拱廊桥",
                    protectionLevel = "全国重点文物保护单位", era = "清", startYear = 1803,
                    length = 63f, span = 20f, lng = 118.99f, lat = 26.92f,
                    description = "屏南木拱廊桥代表之一，桥屋与两岸聚落联系紧密。",
                    source = note
                }
            };
        }

        public static int CountByType(string type)
        {
            return Bridges.Count(b => b.bridgeType == type);
        }

        public static List<BridgeRecord> ByProvince(string province)
        {
            if (string.IsNullOrEmpty(province) || province == "全部") return Bridges;
            return Bridges.Where(b => b.province == province).ToList();
        }
    }
}