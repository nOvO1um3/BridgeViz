using System.Collections.Generic;
using UnityEngine;

namespace BridgeViz
{
    public class WorkshopChallenge : MonoBehaviour
    {
        public class Result
        {
            public bool correct;
            public bool completed;
            public string message;
        }

        private BridgePart[] allParts;
        private readonly Dictionary<string, BridgePart> map = new Dictionary<string, BridgePart>();
        private readonly List<string> stepIds = new List<string> { "arch_lower", "arch_upper", "beams", "deck", "columns", "roof" };
        private readonly string[] stepTitles = { "放置下拱三节苗", "穿插上拱五节苗", "插入横梁", "铺设桥板", "立柱建廊屋", "覆盖屋顶" };
        private readonly string[] stepHints =
        {
            "先选“下拱（三节苗）”，它是编木拱的第一层受力构件。",
            "再选“上拱（五节苗）”，与下拱交错穿插，形成互承结构。",
            "拱骨完成后，插入横向穿插木，把两侧拱架连成整体。",
            "铺上桥面板，形成行人通行的桥面。",
            "在桥面上立柱，搭起廊屋的骨架。",
            "最后覆盖屋顶，保护木构主体。"
        };

        public int CurrentIndex { get; private set; }
        public int Mistakes { get; private set; }
        public bool Completed { get; private set; }
        public bool Active { get; private set; }

        public string CurrentTitle => Completed ? "搭建完成" : stepTitles[Mathf.Clamp(CurrentIndex, 0, stepTitles.Length - 1)];
        public string CurrentHint => Completed ? "你已完成编木拱廊桥的主体搭建，可点击“重新挑战”。" : stepHints[Mathf.Clamp(CurrentIndex, 0, stepHints.Length - 1)];
        public int TotalSteps => stepIds.Count;
        public int Progress => CurrentIndex;

        public void Setup(BridgePart[] parts)
        {
            allParts = parts;
            map.Clear();
            foreach (var p in parts)
            {
                if (p != null) map[p.partId] = p;
            }
            gameObject.SetActive(false);
        }

        public void StartChallenge()
        {
            CurrentIndex = 0;
            Mistakes = 0;
            Completed = false;
            Active = true;
            foreach (var p in allParts)
            {
                if (p == null) continue;
                p.gameObject.SetActive(p.partId == "foundation");
            }
        }

        public void StopChallenge()
        {
            Active = false;
            foreach (var p in allParts)
            {
                if (p != null) p.gameObject.SetActive(true);
            }
        }

        public Result Submit(string partId)
        {
            if (!Active) return new Result { correct = false, message = "挑战尚未开始" };
            if (Completed) return new Result { correct = false, completed = true, message = "已经完成，可重新挑战" };

            string want = stepIds[CurrentIndex];
            if (partId == want)
            {
                if (map.ContainsKey(partId)) map[partId].gameObject.SetActive(true);
                CurrentIndex++;
                if (CurrentIndex >= stepIds.Count)
                {
                    Completed = true;
                    return new Result { correct = true, completed = true, message = "搭建完成！错误 " + Mistakes + " 次" };
                }
                return new Result { correct = true, message = "正确！下一步：" + CurrentTitle };
            }

            Mistakes++;
            return new Result { correct = false, message = "顺序不对。提示：" + CurrentHint };
        }
    }
}