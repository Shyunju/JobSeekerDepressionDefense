using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 12월 달력 팝업 (기획서 8-5). 상단 바의 날짜를 클릭하면 열린다.
    ///  - 오늘은 강조, 지난 날은 흐리게.
    ///  - 시즌·필수 이벤트는 미리 표시하고, 돌발 이벤트는 생긴 뒤에 그날 칸에 기록된다.
    ///  - 날짜를 클릭하면 아래에 이벤트 조건과 필요한 스탯을 보여준다.
    /// </summary>
    public class CalendarView : MonoBehaviour
    {
        public TMP_Text titleText;
        public CalendarDayCellView[] cells;
        public TMP_Text detailText;
        public Button closeButton;

        GameManager _gm;
        int _selectedDay = -1;
        bool _bound;

        public bool IsOpen => gameObject.activeSelf;

        void Bind()
        {
            if (_bound) return;
            _bound = true;
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (cells != null)
                foreach (var cell in cells)
                {
                    if (cell == null || cell.button == null) continue;
                    var c = cell;
                    cell.button.onClick.AddListener(() => Select(c.day));
                }
        }

        public void Open(GameManager gm)
        {
            Bind();
            _gm = gm;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _selectedDay = gm != null && gm.State != null ? gm.State.Day : 1;
            Render();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Select(int day)
        {
            _selectedDay = day;
            Render();
        }

        public void Render()
        {
            if (_gm == null || _gm.State == null) return;
            var state = _gm.State;
            var cfg = _gm.Config;

            if (titleText != null)
            {
                var d = cfg.GetDate(1);
                titleText.text = $"<b>{d.Year}년 {d.Month}월</b>  <size=18>오늘 {cfg.FormatDate(state.Day)} · D-{cfg.totalDays - state.Day}</size>";
            }

            if (cells != null)
                foreach (var cell in cells)
                    if (cell != null)
                        cell.SetContent(CellText(cell.day), cell.day == state.Day, cell.day < state.Day, cell.day == _selectedDay);

            if (detailText != null) detailText.text = DetailText(_selectedDay);
        }

        string CellText(int day)
        {
            var sb = new StringBuilder();
            var records = _gm.State.GetEventRecords(day);
            var recorded = new HashSet<GameEventData>();
            foreach (var r in records)
            {
                recorded.Add(r.Event);
                AppendLine(sb, r.Event, $"{Label(r.Event)} {r.ResultLabel}".TrimEnd());
            }
            foreach (var ev in _gm.Events.GetAnnouncedOn(day))
                if (!recorded.Contains(ev)) AppendLine(sb, ev, Label(ev));
            return sb.ToString();
        }

        static string Label(GameEventData ev) => string.IsNullOrEmpty(ev.calendarLabel) ? ev.title : ev.calendarLabel;

        static void AppendLine(StringBuilder sb, GameEventData ev, string text)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(ev.placeholderColor, Color.white, 0.45f))}>{text}</color>");
        }

        string DetailText(int day)
        {
            var state = _gm.State;
            var cfg = _gm.Config;
            if (day < 1 || day > cfg.totalDays) return "";

            string when = day == state.Day ? "오늘" : day < state.Day ? "지난 날" : $"D-{cfg.totalDays - day} · {day - state.Day}일 뒤";
            var sb = new StringBuilder($"<b>{cfg.FormatDate(day)}</b>  <size=16>{when}</size>");

            var records = state.GetEventRecords(day);
            var recorded = new HashSet<GameEventData>();
            foreach (var r in records)
            {
                recorded.Add(r.Event);
                sb.Append($"\n• <b>{r.Event.title}</b> ({r.Event.kind.DisplayName()})");
                if (!string.IsNullOrEmpty(r.ResultLabel)) sb.Append($" — 결과: <b>{r.ResultLabel}</b>");
            }

            var upcoming = new List<GameEventData>();
            foreach (var ev in _gm.Events.GetAnnouncedOn(day))
                if (!recorded.Contains(ev)) upcoming.Add(ev);

            foreach (var ev in upcoming)
            {
                sb.Append($"\n• <b>{ev.title}</b> ({ev.kind.DisplayName()}) · {ev.TimeLabel}");
                sb.Append($"\n   조건: {ev.BuildConditionLabel(state.Stats)}");
                sb.Append($"\n   <size=15>{ev.successLabel}: {GameEventData.BuildEffectLabel(ev.successEffects)}  /  {ev.failLabel}: {GameEventData.BuildEffectLabel(ev.failEffects)}</size>");
            }

            if (records.Count == 0 && upcoming.Count == 0)
                sb.Append(day < state.Day ? "\n별일 없던 날." : "\n예정된 이벤트가 없어요. (돌발 이벤트는 미리 알 수 없어요)");
            return sb.ToString();
        }
    }
}
