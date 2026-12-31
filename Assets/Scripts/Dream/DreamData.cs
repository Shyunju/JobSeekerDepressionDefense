using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>불안한 말과, 탄환에 맞으면 바뀌는 응원의 말.</summary>
    public class DreamWorry
    {
        public string Text;
        public string Comfort;
    }

    /// <summary>꿈 미니게임에 나오는 말 모음 (dream.json).</summary>
    public class DreamBook
    {
        public readonly List<DreamWorry> Worries = new List<DreamWorry>();
        public readonly List<string> Cheers = new List<string>();
        public readonly List<string> FriendLines = new List<string>();
        public string Thanks = "";
        public string[] SuccessLogs = new string[0];
        public string[] FailLogs = new string[0];

        /// <summary>한 판을 할 수 있을 만큼 채워져 있는지.</summary>
        public bool IsPlayable => Worries.Count > 0 && Cheers.Count > 0;

        public string RandomLog(bool success)
        {
            var logs = success ? SuccessLogs : FailLogs;
            return logs.Length == 0 ? "" : logs[UnityEngine.Random.Range(0, logs.Length)];
        }
    }

    /// <summary>탄환 특성. 꿈을 꾸기 시작할 때 의욕·자존감·유대감 중 가장 높은 스탯이 정하고, 동률이면 모두 가진다.</summary>
    [Flags]
    public enum DreamTrait
    {
        None = 0,
        Big = 1,   // 의욕: 크기 2.5배
        Split = 2, // 자존감: 세 갈래
        Burst = 4, // 유대감: 폭발
    }

    /// <summary>꿈을 꾸기 시작할 때의 정보. 메인 게임이 만들어 꿈 씬에 넘긴다.</summary>
    public class DreamRequest
    {
        public readonly GameConfig Config;
        public readonly DreamBook Book;
        public readonly int Depression;
        /// <summary>보호막 내구도 (잠들기 직전의 체력).</summary>
        public readonly int Shield;
        /// <summary>보호막의 최대 수치. 체력 스탯의 최대값과 같다.</summary>
        public const int MaxShield = 100;
        public readonly bool HasFriendLines;
        public readonly DreamTrait Trait;
        /// <summary>오늘 한 행동에 대한 칭찬.</summary>
        public readonly List<string> Praises;

        public DreamRequest(GameConfig config, DreamBook book, StatBlock stats, int stamina, List<string> praises)
        {
            Config = config;
            Book = book;
            Depression = stats[StatType.Depression];
            Shield = Mathf.Max(1, stamina);
            HasFriendLines = stats[StatType.Bond] >= config.dreamFriendBondThreshold;
            Trait = PickTrait(stats[StatType.Motivation], stats[StatType.SelfEsteem], stats[StatType.Bond]);
            Praises = praises;
        }

        /// <summary>0 = 발생 기준 우울도, 1 = 가장 어려운 우울도(기본 70) 이상.</summary>
        public float Difficulty => Depression >= Config.dreamHardestDepression
            ? 1f
            : Mathf.InverseLerp(Config.dreamDepressionThreshold, Config.dreamHardestDepression, Depression);

        public static DreamTrait PickTrait(int motivation, int selfEsteem, int bond)
        {
            int top = Mathf.Max(motivation, Mathf.Max(selfEsteem, bond));
            var trait = DreamTrait.None;
            if (motivation == top) trait |= DreamTrait.Big;
            if (selfEsteem == top) trait |= DreamTrait.Split;
            if (bond == top) trait |= DreamTrait.Burst;
            return trait;
        }
    }

    public class DreamResult
    {
        public bool Success;
        /// <summary>응원으로 바꾼 불안한 말의 수.</summary>
        public int Comforted;
    }

    public enum DreamCardKind { Cheer, Praise, Friend }

    public class DreamCard
    {
        public string Text;
        public DreamCardKind Kind;
        public string Key => Normalize(Text);

        /// <summary>입력 비교용: 띄어쓰기와 문장 부호를 무시한다.</summary>
        public static string Normalize(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in (text ?? "").Normalize(NormalizationForm.FormC))
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }

    /// <summary>응원 카드 더미. 다 쓰면 다시 섞고, 화면에 이미 있는 말은 피한다.</summary>
    public class DreamDeck
    {
        readonly List<DreamCard> _common = new List<DreamCard>();
        readonly List<DreamCard> _special = new List<DreamCard>();
        readonly Queue<DreamCard> _commonQueue = new Queue<DreamCard>();
        readonly Queue<DreamCard> _specialQueue = new Queue<DreamCard>();

        public DreamDeck(DreamRequest request)
        {
            var keys = new HashSet<string>();
            void Add(List<DreamCard> list, IEnumerable<string> texts, DreamCardKind kind)
            {
                foreach (var t in texts)
                {
                    var card = new DreamCard { Text = t, Kind = kind };
                    if (card.Key.Length > 0 && keys.Add(card.Key)) list.Add(card);
                }
            }
            Add(_special, request.Praises, DreamCardKind.Praise);
            if (request.HasFriendLines) Add(_special, request.Book.FriendLines, DreamCardKind.Friend);
            Add(_common, request.Book.Cheers, DreamCardKind.Cheer);
        }

        /// <param name="special">칭찬·친구의 말을 먼저 뽑을지</param>
        public DreamCard Draw(bool special, ICollection<string> onTable)
        {
            return (special ? Draw(_special, _specialQueue, onTable) : null)
                   ?? Draw(_common, _commonQueue, onTable)
                   ?? Draw(_special, _specialQueue, onTable);
        }

        static DreamCard Draw(List<DreamCard> all, Queue<DreamCard> queue, ICollection<string> onTable)
        {
            for (int i = 0; i < all.Count * 2; i++)
            {
                if (queue.Count == 0)
                {
                    var shuffled = new List<DreamCard>(all);
                    for (int j = shuffled.Count - 1; j > 0; j--)
                    {
                        int k = UnityEngine.Random.Range(0, j + 1);
                        (shuffled[j], shuffled[k]) = (shuffled[k], shuffled[j]);
                    }
                    foreach (var c in shuffled) queue.Enqueue(c);
                }
                var card = queue.Dequeue();
                if (!onTable.Contains(card.Key)) return card;
            }
            return null;
        }
    }
}
