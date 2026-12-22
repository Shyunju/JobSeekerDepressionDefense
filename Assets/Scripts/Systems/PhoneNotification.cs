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

    /// <summary>알림 앱 종류. 앱 이름은 texts.json 의 phone.app 에서 바꿀 수 있다 (가상의 앱 이름 사용).</summary>
    public static class PhoneApps
    {
        public static string Bank => GameText.Get("phone.app.bank");
        public static string Message => GameText.Get("phone.app.message");
        public static string Mail => GameText.Get("phone.app.mail");
        public static string Alarm => GameText.Get("phone.app.alarm");
        public static string Calendar => GameText.Get("phone.app.calendar");

        public static readonly Color BankColor = new Color(0.2f, 0.45f, 0.95f);
        public static readonly Color MessageColor = new Color(0.3f, 0.75f, 0.35f);
        public static readonly Color MailColor = new Color(0.85f, 0.3f, 0.3f);
        public static readonly Color AlarmColor = new Color(0.95f, 0.6f, 0.2f);
        public static readonly Color CalendarColor = new Color(0.6f, 0.45f, 0.9f);
    }
}
