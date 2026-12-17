using CarMatch.Core;

namespace CarMatch.Game
{
    // Máy trạng thái bước hướng dẫn: chỉ cần kết quả mỗi lần chạm (TapResult).
    // Việc khoá xe (lockToHighlight) do GameController áp dụng bằng Current; ở đây chỉ qua bước.
    // Bước `panel` = trang của bảng lớn: các bước panel liền nhau là một nhóm, người chơi lật trang (PanelNext/PanelPrev) rồi ClosePanel để đi tiếp.
    public class TutorialRunner
    {
        readonly TutorialStep[] steps;
        public int Index { get; private set; }
        public int Count => steps.Length;
        public bool IsLastStep => Index >= steps.Length - 1;
        public TutorialStep LastCompleted { get; private set; }   // bước vừa hoàn thành ở lần OnTap gần nhất (để lấy praise)

        public TutorialRunner(TutorialStep[] steps) { this.steps = steps; }

        public TutorialStep Current => Index < steps.Length ? steps[Index] : null;

        // Xong hướng dẫn: đã đóng hết bảng cuối (Index vượt cuối), hoặc đang đứng ở bước cuối KHÔNG phải bảng (kiểu cũ: "none" đứng yên).
        public bool IsFinished => Index >= steps.Length || (Index == steps.Length - 1 && !steps[Index].panel);

        // ----- bảng lớn -----
        public bool IsPanel => Current != null && Current.panel;
        public int PanelFirst { get { int i = System.Math.Min(Index, steps.Length); while (i > 0 && steps[i - 1].panel) i--; return i; } }   // bước đầu của nhóm panel hiện tại
        public int PanelPageCount { get { if (!IsPanel) return 0; int i = Index; while (i + 1 < steps.Length && steps[i + 1].panel) i++; return i - PanelFirst + 1; } }
        public int PanelPage => IsPanel ? Index - PanelFirst : 0;   // trang hiện tại (từ 0)
        public bool PanelNext() { if (!IsPanel || PanelPage >= PanelPageCount - 1) return false; Index++; return true; }
        public bool PanelPrev() { if (!IsPanel || PanelPage <= 0) return false; Index--; return true; }
        // Đóng bảng: nhảy qua hết nhóm panel sang bước kế (hoặc xong hướng dẫn nếu đó là nhóm cuối).
        public void ClosePanel() { if (IsPanel) Index = PanelFirst + PanelPageCount; }

        // Số bước thao tác (không tính trang bảng) và vị trí bước thao tác hiện tại (từ 0): cho hàng chấm trong hộp nhỏ.
        public int ActionCount { get { int n = 0; foreach (var s in steps) if (!s.panel) n++; return n; } }
        public int ActionIndex { get { int n = 0; for (int i = 0; i < Index && i < steps.Length; i++) if (!steps[i].panel) n++; return n; } }

        // Trả true nếu vừa sang bước mới (LastCompleted = bước vừa xong).
        public bool OnTap(TapResult r)
        {
            var s = Current;
            LastCompleted = null;
            if (s == null || s.panel) return false;   // bước bảng chỉ đi tiếp bằng ClosePanel
            bool ok;
            switch (s.advanceOn)
            {
                case "tap": ok = r.Outcome == TapOutcome.Exited || r.Outcome == TapOutcome.Blocked; break;
                case "exit": ok = r.Outcome == TapOutcome.Exited; break;
                case "blocked": ok = r.Outcome == TapOutcome.Blocked; break;
                case "match": ok = r.Matched.Count > 0; break;
                case "barrier": ok = r.OpenedBarriers.Count > 0; break;
                default: ok = false; break;   // "none": đứng yên ở bước cuối
            }
            if (ok && Index < steps.Length - 1) { LastCompleted = s; Index++; return true; }
            return false;
        }
    }
}
