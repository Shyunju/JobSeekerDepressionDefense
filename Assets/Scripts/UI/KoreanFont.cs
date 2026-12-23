using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// TextMeshPro 한글 폰트.
    ///  - 에디터: Resources/DepressionDefense/Fonts/KoreanFont SDF 에셋 (Tools 메뉴 / 씬 자동 업데이트가 만든다).
    ///    OS 의 맑은 고딕을 참조하는 동적(Dynamic OS) 폰트 에셋이라 폰트 파일을 프로젝트에 넣지 않는다.
    ///  - 에셋이 없으면 실행 중에 OS 폰트로 임시 폰트 에셋을 만든다 (씬에는 저장되지 않음).
    /// 정식 폰트를 쓰려면 TTF 로 TMP 폰트 에셋을 만들어 같은 경로에 두거나 GameUI 의 Korean Font 에 넣는다.
    /// </summary>
    public static class KoreanFont
    {
        public const string ResourcePath = "DepressionDefense/Fonts/KoreanFont SDF";
        public const string SymbolResourcePath = "DepressionDefense/Fonts/SymbolFallback SDF";
        /// <summary>폰트 에셋을 만들 때 표본 크기. 작을수록 아틀라스 하나에 글자가 많이 들어간다.</summary>
        public const int SamplingPointSize = 40;

        /// <summary>한글 OS 폰트 후보 (윈도우, 맥, 리눅스 순)</summary>
        public static readonly string[] KoreanFamilies = { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic" };
        /// <summary>한글 폰트에 없는 기호(▮ 등)를 채울 OS 폰트 후보</summary>
        public static readonly string[] SymbolFamilies = { "Segoe UI Symbol", "Apple Symbols", "DejaVu Sans" };

        static TMP_FontAsset _asset;

        /// <summary>UI 글자에 쓸 한글 폰트 에셋.</summary>
        public static TMP_FontAsset Asset
        {
            get
            {
                if (_asset != null) return _asset;
                _asset = Resources.Load<TMP_FontAsset>(ResourcePath);
                if (_asset == null && Application.isPlaying)
                {
                    _asset = CreateFromOS(KoreanFamilies, out _);
                    var symbol = CreateFromOS(SymbolFamilies, out _);
                    if (_asset != null && symbol != null)
                        _asset.fallbackFontAssetTable = new List<TMP_FontAsset> { symbol };
                }
                return _asset;
            }
        }

        /// <summary>에셋을 새로 만든 뒤 다시 읽게 한다.</summary>
        public static void ClearCache() => _asset = null;

        /// <summary>families 중 OS 에 있는 첫 폰트로 동적 폰트 에셋을 만든다. 없으면 null.</summary>
        public static TMP_FontAsset CreateFromOS(string[] families, out string usedFamily)
        {
            usedFamily = null;
            foreach (var family in families)
            {
                TMP_FontAsset asset = null;
                try
                {
                    asset = TMP_FontAsset.CreateFontAsset(family, "Regular", SamplingPointSize);
                }
                catch (System.Exception)
                {
                    asset = null;
                }
                if (asset == null) continue;
                usedFamily = family;
                return asset;
            }
            return null;
        }

        /// <summary>TextAnchor(예전 Text 정렬) → TextMeshPro 정렬.</summary>
        public static TextAlignmentOptions ToTmp(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                default: return TextAlignmentOptions.BottomRight;
            }
        }
    }
}
