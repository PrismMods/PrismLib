using System;
using System.Collections.Generic;

namespace PrismLib.UI.Toolkit
{
    /* Text in the player's language. English is the key, as in the mods' own Loc tables, so
       anything untranslated shows in English. Ui.Text and Ui.Btn look every string up, so page code
       never has to — the convention the mods' uGUI builders already follow.

       A string is translated only by the table of whoever wrote it. English keys carry no context,
       so a lookup in someone else's table finds the same word in another sense: CamDisplay's
       "Undo" (remove the camera patch) came out as the editor's 실행 취소. So:
       - PrismLib's own table (below) answers only Own(), which PrismLib's code calls for its own
         words, and the rows PrismLib registers itself (owner "PrismLib").
       - A settings row is built with Owner set to its mod's name; then only that mod's
         translators answer, and a mod with no table shows English.
       - Elsewhere (a mod's own menu) every registered translator answers, in order. */
    public static class Words
    {
        /// "ko" for Korean; anything else (or null) is English. Each bridge points this at its own
        /// language setting; they all follow the game by default, so the last one set agrees.
        public static Func<string> Language;

        private static readonly List<Func<string, string>> _translators = new List<Func<string, string>>();
        private static readonly List<string> _assemblies = new List<string>();

        /// Whose strings are being built: a settings row's mod (its Prism name), or null.
        internal static string Owner;

        internal const string Self = "PrismLib";

        /// Titles every bridge passes for the shared windows, and their Close button: PrismLib's words whoever builds them.
        private static readonly HashSet<string> Shared = new HashSet<string> { "Prism · Settings", "Prism · Debug", "Close" };

        /// A mod's own table: return the translation, or null when it has none.
        public static void AddTranslator(Func<string, string> t)
        {
            if (t == null) return;
            _translators.Add(t);
            _assemblies.Add(AssemblyOf(t));
        }

        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            string owner = Owner;
            if (owner == Self || Shared.Contains(english)) return Own(english);
            for (int i = 0; i < _translators.Count; i++)
            {
                if (owner != null && !Owns(_assemblies[i], owner)) continue;
                string s = null;
                try { s = _translators[i](english); } catch { }
                if (!string.IsNullOrEmpty(s) && s != english) return s;
            }
            return english;
        }

        /// T for a sentence with a value in it: translate the pattern, then fill it.
        public static string F(string englishFormat, params object[] args)
        {
            try { return string.Format(T(englishFormat), args); }
            catch (FormatException) { return string.Format(englishFormat, args); }
        }

        /// Builds with only `owner`'s table translating (see above).
        internal static void As(string owner, Action build)
        {
            var was = Owner;
            Owner = owner;
            try { build(); } finally { Owner = was; }
        }

        /// PrismLib's own words, from its own table only.
        internal static string Own(string english)
        {
            string ko;
            return !string.IsNullOrEmpty(english) && IsKorean() && Korean.TryGetValue(english, out ko) ? ko : english;
        }

        internal static string OwnF(string englishFormat, params object[] args)
        {
            try { return string.Format(Own(englishFormat), args); }
            catch (FormatException) { return string.Format(englishFormat, args); }
        }

        /* A translator belongs to the mod whose code it is: the bridges register a lambda over
           their own Loc table, compiled into the mod's assembly, and every Prism mod's assembly is
           named after its Prism name (Topaz, Sapphire, CamDisplay or CamDisplayUmm). This works
           with mods already released, which register with no owner.
           ponytail: name match; an AddTranslator(owner, t) overload if a mod's assembly is ever
           named otherwise. */
        private static string AssemblyOf(Func<string, string> t)
        {
            try { return t.Method.DeclaringType.Assembly.GetName().Name; } catch { return null; }
        }

        private static bool Owns(string assembly, string owner)
            => assembly != null && assembly.StartsWith(owner, StringComparison.OrdinalIgnoreCase);

        internal static bool IsKorean()
        {
            try { return Language != null && Language() == "ko"; } catch { return false; }
        }

        // PrismLib's own words, read through Own(). Terms follow the mods' tables (스톱 for a gradient stop, 실행 취소, 사용 중).
        private static readonly Dictionary<string, string> Korean = new Dictionary<string, string>
        {
            { "Prism · Settings", "Prism · 설정" },
            { "Prism · Debug", "Prism · 디버그" },
            { "Settings", "설정" },
            { "Close", "닫기" },
            { "Screen", "화면" },
            { "Done", "완료" },
            { "Nothing to arrange yet", "배치할 항목 없음" },
            { "Drag to move · drag a corner to resize · Alt: no snapping · Ctrl+Z: undo", "끌어서 이동 · 모서리를 끌어 크기 조절 · Alt: 스냅 끄기 · Ctrl+Z: 되돌리기" },
            { "Drag to move · drag a corner to resize · ⌥: no snapping · ⌘Z: undo", "끌어서 이동 · 모서리를 끌어 크기 조절 · ⌥: 스냅 끄기 · ⌘Z: 되돌리기" },
            { "Closest", "가장 가까운 곳" },
            { "Nearest anchor", "가장 가까운 기준점" },
            { "Crop by dragging", "끌어서 자르기" },
            { "X position", "X 위치" },
            { "Y position", "Y 위치" },
            { "Size", "크기" },
            { "Rotation", "회전" },
            { "Anchor", "기준점" },
            { "Crop left %", "왼쪽 자르기 %" },
            { "Crop bottom %", "아래쪽 자르기 %" },
            { "Crop right %", "오른쪽 자르기 %" },
            { "Crop top %", "위쪽 자르기 %" },
            { "Crop", "자르기" },
            { "Report", "문제 보고" },
            { "Report a problem", "문제 보고" },
            { "Sends this mod's log, the game's log and the loader's log to the developer. Your home folder, user name and Steam ID are removed first.", "이 모드의 로그, 게임 로그와 로더 로그를 개발자에게 보냅니다. 홈 폴더, 사용자 이름과 Steam ID는 먼저 제거됩니다." },
            { "What went wrong?", "어떤 문제가 발생했습니까?" },
            { "Describe what went wrong first.", "먼저 어떤 문제가 발생했는지 적어 주십시오." },
            { "Send this report to the developer?", "이 보고서를 개발자에게 보내시겠습니까?" },
            { "Discord name (optional, for a reply)", "Discord 이름 (선택 사항, 답변용)" },
            { "Send", "보내기" },
            { "Cancel", "취소" },
            { "Sending…", "보내는 중…" },
            { "Report sent. Your report ID is {0} (copied).", "보고서를 보냈습니다. 보고서 ID: {0} (복사됨)" },
            { "Suggest", "기능 제안" },
            { "Suggest a feature", "기능 제안" },
            { "Sends your idea to the developer. No logs are attached.", "아이디어를 개발자에게 보냅니다. 로그는 함께 보내지 않습니다." },
            { "What would you like added?", "어떤 기능을 원하십니까?" },
            { "Describe your idea first.", "먼저 아이디어를 적어 주십시오." },
            { "Send this suggestion to the developer?", "이 제안을 개발자에게 보내시겠습니까?" },
            { "Suggestion sent. Its ID is {0} (copied).", "제안을 보냈습니다. 제안 ID: {0} (복사됨)" },
            { "Could not reach the report server. Check your internet connection.", "보고 서버에 연결할 수 없습니다. 인터넷 연결을 확인하십시오." },
            { "Too many reports have been sent. Wait a minute and try again.", "보고서를 너무 많이 보냈습니다. 1분 후 다시 시도하십시오." },
            { "The report exceeds the 5 MB size limit. Restart the game so its log starts fresh, repeat the problem, then send again.", "보고서가 최대 크기(5 MB)를 초과합니다. 게임을 다시 시작해 로그를 새로 만든 뒤 문제를 다시 일으키고 보내십시오." },
            { "The report server rejected the report. Try again in a few minutes; if it keeps failing, tell the developer directly.", "보고 서버가 보고서를 거부했습니다. 몇 분 뒤 다시 시도하고, 계속 실패하면 개발자에게 직접 알리십시오." },
            { "General", "일반" },
            { "Search settings…", "설정 검색…" },
            { "Nothing matches.", "일치하는 항목이 없습니다." },
            { "No setting matches '{0}'", "'{0}'에 맞는 설정이 없습니다" },
            { "Nothing here yet", "아직 아무것도 없습니다" },
            { "This page failed to build — see the log.", "이 페이지를 만들지 못했습니다. 문제 보고로 로그를 개발자에게 보낼 수 있습니다." },
            { "{0} — not rebindable here", "{0} — 여기서는 바꿀 수 없습니다" },
            { "Run", "실행" },
            { "Undo", "실행 취소" },
            { "Redo", "다시 실행" },
            { "Undo {0}", "실행 취소: {0}" },
            { "Redo {0}", "다시 실행: {0}" },
            { "Sure?", "정말입니까?" },
            { "Active", "사용 중" },
            { "unbound", "없음" },
            { "press a key…", "키를 누르십시오…" },
            { "Refresh", "새로고침" },
            { "Clear", "지우기" },
            { "Open folder", "폴더 열기" },
            { "Line numbers", "줄 번호" },
            { "Show [dbg] and [perf] lines", "[dbg] · [perf] 줄 보기" },
            { "Click the strip to add a stop.", "띠를 클릭하면 스톱이 추가됩니다." },
            { "Stop color", "스톱 색" },
            { "Position", "위치" },
            { "Add stop", "스톱 추가" },
            { "Remove stop", "스톱 제거" },
            { "Restart to finish updating", "재시작하면 업데이트가 끝납니다" },
            { "{0} updated. Restart the game to load the new version.", "{0} 업데이트를 설치했습니다. 게임을 다시 시작하면 새 버전을 불러옵니다." },
            { " and ", ", " },
            { "{0} {1} is available", "{0} {1} 업데이트 있음" },
            { "Click to update", "클릭하면 업데이트합니다" },
            { "Downloading {0} {1}…", "{0} {1} 다운로드 중…" },
            { "{0} {1} is installed", "{0} {1} 설치 완료" },
            { "Restart the game to apply it", "게임을 다시 시작하면 적용됩니다" },
            { "{0} could not be updated", "{0} 업데이트 실패" },
            { "Restart the game to try again", "게임을 다시 시작하면 다시 시도합니다" },
            { "Remember my choice", "선택 기억하기" },
            { "Change it later in Prism · Settings", "나중에 Prism · 설정에서 바꿀 수 있습니다" },
            { "Later", "나중에" },
            { "Restart now", "지금 다시 시작" },
            // PrismLib's own settings (Prism.DescribeOwnSettings), shown in Prism · Settings.
            { "Show FPS", "FPS 표시" },
            { "Animation duration (ms)", "애니메이션 길이 (ms)" },
            { "Length of a standard transition in every Prism window. 0 turns animation off.", "모든 Prism 창의 기본 전환 길이입니다. 0이면 애니메이션이 꺼집니다." },
            { "Frame rate in the bottom-right corner, for every Prism mod", "오른쪽 아래에 프레임 레이트를 표시합니다 (모든 Prism 모드 공통)" },
            { "Animation", "애니메이션" },
            { "Smooth scrolling", "부드러운 스크롤" },
            { "Glide to where the mouse wheel sends you instead of jumping, in every Prism window.", "마우스 휠로 스크롤할 때 모든 Prism 창에서 바로 건너뛰지 않고 부드럽게 움직입니다." },
            { "After a mod update", "모드 업데이트 후" },
            { "What to do once a Prism mod has installed an update", "Prism 모드가 업데이트를 설치한 뒤 할 일" },
            { "Updates", "업데이트" },
            { "Ask", "묻기" },
            { "Restart later", "나중에 다시 시작" },
            { "Window", "창" },
            { "Extra window sizes", "추가 창 크기" },
            { "Aspect ratio", "화면 비율" },
            { "All", "전체" },
            { "Shortcuts", "단축키" },
            { "Prism settings", "Prism 설정" },
            { "Opens this window. Click, then press a key together with Ctrl, Alt or Cmd, or one of F1 to F15.", "이 창을 엽니다. 클릭한 다음 Ctrl, Alt, Cmd와 다른 키를 함께 누르거나 F1~F15 중 하나를 누르십시오." },
            { "Prism debug window", "Prism 디버그 창" },
            { "Opens the window with every Prism mod's log. Click, then press a key together with Ctrl, Alt or Cmd, or one of F1 to F15.", "모든 Prism 모드의 로그가 있는 창을 엽니다. 클릭한 다음 Ctrl, Alt, Cmd와 다른 키를 함께 누르거나 F1~F15 중 하나를 누르십시오." },
            { "Loading screen", "로딩 화면" },
            { "Prism logo", "Prism 로고" },
            { "Shows the Prism logo while a level opens or closes.", "레벨을 열거나 나갈 때 Prism 로고를 표시합니다." },
            { "Loading bar", "로딩 막대" },
            { "Shows a bar that fills while a level opens or closes.", "레벨을 열거나 나갈 때 차오르는 막대를 표시합니다." },
            { "Lists only sizes of this shape in the game's Resolution setting. The size in use always stays listed.", "게임의 해상도 설정에 이 비율의 크기만 표시합니다. 지금 쓰는 크기는 항상 표시됩니다." },
            { "Added to the game's Resolution setting when they fit your screen. Add your own, like 2880x1620, or clear this for none. 16:9 sizes suit YouTube.", "화면에 맞는 크기를 게임의 해상도 설정에 추가합니다. 2880x1620처럼 원하는 크기를 더하거나, 비우면 추가하지 않습니다. 유튜브 녹화에는 16:9 크기가 좋습니다." },
        };
    }
}
