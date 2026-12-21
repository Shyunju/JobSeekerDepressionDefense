using UnityEngine;

namespace DepressionDefense
{
    /// <summary>휴대폰 알림 하나 (은행 앱, 메시지 등).</summary>
    public class PhoneNotification
    {
        public string App;      // 앱 이름: "가나은행", "메시지"
        public Color AppColor;  // 앱 아이콘 임시 색
        public string Title;    // 굵게 표시: "체크카드 승인", "엄마"
        public string Body;     // 내용
        public int Day;
        public int Hour;

        public PhoneNotification(string app, Color appColor, string title, string body, int day, int hour)
        {
            App = app;
            AppColor = appColor;
            Title = title;
            Body = body;
            Day = day;
            Hour = hour;
        }
    }

    /// <summary>알림 앱 종류와 문구 모음. (가상의 앱 이름 사용)</summary>
    public static class PhoneApps
    {
        public const string Bank = "가나은행";
        public const string Message = "메시지";
        public const string Mail = "메일";
        public const string Alarm = "시계";
        public const string Calendar = "캘린더";

        public static readonly Color BankColor = new Color(0.2f, 0.45f, 0.95f);
        public static readonly Color MessageColor = new Color(0.3f, 0.75f, 0.35f);
        public static readonly Color MailColor = new Color(0.85f, 0.3f, 0.3f);
        public static readonly Color AlarmColor = new Color(0.95f, 0.6f, 0.2f);
        public static readonly Color CalendarColor = new Color(0.6f, 0.45f, 0.9f);

        public static readonly string[] ParentMessages =
        {
            "밥은 잘 챙겨 먹고 있지? 무리하지 말고.",
            "엄마는 너 믿는다. 천천히 해도 돼.",
            "날 추워졌다. 따뜻하게 입고 다녀.",
            "주말에 반찬 보내줄게. 힘내!",
            "아빠가 너 요즘 어떻게 지내냐고 묻더라. 잘 지내지?",
        };

        public static string RandomParentMessage() => ParentMessages[Random.Range(0, ParentMessages.Length)];
    }
}
