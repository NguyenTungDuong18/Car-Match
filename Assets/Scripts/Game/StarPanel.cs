using UnityEngine;
using UnityEngine.UI;
using CarMatch.Core;

namespace CarMatch.Game
{
    // Bảng tiêu chí sao ở góc trên bên phải HUD: mỗi sao một dòng (Thắng màn / Bãi chờ tối đa N xe x/N / Va chạm tối đa M lần y/M).
    // Hình tạo lúc chạy (như BankMeter), không nhận chạm. GameController gọi Show(...) mỗi frame; chữ chỉ dựng lại khi số đổi (không rác).
    // Dòng trượt tiêu chí thì mờ đi, thay sao bằng dấu X đỏ (UiArt.Cross) và lắc ngắn một lần.
    public class StarPanel : MonoBehaviour
    {
        class Row { public RectTransform rt; public Image star, cross; public Text label, count; public CanvasGroup group; public bool failed; public float t = ShakeTime; }

        // Kích thước gốc (k = 1, đơn vị Canvas): chiều rộng ÔM theo chữ (kẹp MinW..MaxW), chiều cao cố định.
        public const float RowH = 42f, Pad = 6f, MinW = 250f, MaxW = 430f;
        public const float Height = 3 * RowH + 2 * Pad;
        public const float PortraitScale = 1.45f;   // màn dọc (điện thoại): phóng cả bảng (kích thước + cỡ chữ) để chữ >= ~15px ở 375x812; màn ngang dùng 1
        const float IconX = 12f, IconSize = 32f, TextX = 52f, RightPad = 14f, CountGap = 14f, LabelFont = 28f, CountFont = 30f;
        const float ShakeTime = 0.5f;
        const int WinRow = 0, BankRow = 1, BlockedRow = 2;

        readonly Row[] rows = new Row[3];
        RectTransform rt;
        bool fresh = true;
        Vector2 lastCanvasSize;
        Graphic[] graphics;
        float k = 1f, baseWidth = MinW, countW;
        int lastMaxBank = -1, lastMaxBlocked = -1, lastBank = -1, lastBlocked = -1;

        public bool Visible => gameObject.activeSelf;
        public bool BankFailed => rows[BankRow].failed;
        public bool BlockedFailed => rows[BlockedRow].failed;
        public bool CrossVisible(int row) => rows[row].cross.gameObject.activeSelf;
        public string Label(int row) => rows[row].label.text;
        public float Scale => k;
        public int LabelSize(int row) => rows[row].label.fontSize;
        public string Count(int row) => rows[row].count.text;
        public float RowAlpha(int row) => rows[row].group.alpha;
        public RectTransform Rect => rt;
        public bool LabelsFit { get { foreach (var r in rows) if (r.label.preferredWidth > r.label.rectTransform.rect.width + 1f) return false; return true; } }

        public void Init(Font font)
        {
            rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            var bg = gameObject.AddComponent<Image>();
            bg.sprite = UiArt.Round; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = UiTheme.Ppum(UiTheme.RadCell);
            bg.color = UiTheme.Bar; bg.raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                var r = rows[i] = new Row();
                r.rt = UiArt.NewRect("Row" + (i + 1), rt);
                r.rt.anchorMin = r.rt.anchorMax = r.rt.pivot = new Vector2(0, 1);
                r.group = r.rt.gameObject.AddComponent<CanvasGroup>();
                r.group.interactable = false; r.group.blocksRaycasts = false;
                r.star = NewIcon("Star", r.rt, UiArt.Star, UiTheme.StarOn);
                r.cross = NewIcon("Cross", r.rt, UiArt.Cross, Color.white);
                r.cross.gameObject.SetActive(false);
                r.label = UiArt.NewText("Label", r.rt, font, "", Mathf.RoundToInt(LabelFont), Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
                if (i == WinRow) { r.count = null; continue; }
                r.count = UiArt.NewText("Count", r.rt, font, "", Mathf.RoundToInt(CountFont), UiTheme.Gold, FontStyle.Bold, TextAnchor.MiddleRight);
            }
            Configure(5, 2);
            Layout(1f);
            Hide();
        }

        // Kích thước thật (px Canvas) của bảng ở hệ số `scale` với ngưỡng đã Configure: GameController dùng để đặt chỗ và chừa chỗ cho camera, không đụng layout.
        public Vector2 SizeFor(float scale) => new Vector2(Mathf.Round(baseWidth * scale), Mathf.Round(Height * scale));

        // Ngưỡng của màn đổi: đặt chữ các nhãn rồi đo để biết bề rộng ôm chữ (đo ở cỡ gốc k = 1 rồi Layout lại theo k hiện tại).
        public void Configure(int maxBank, int maxBlocked)
        {
            lastMaxBank = maxBank; lastMaxBlocked = maxBlocked; lastBank = lastBlocked = -1;
            rows[WinRow].label.text = UiText.StarGoalWin;
            rows[BankRow].label.text = string.Format(UiText.StarGoalBankFormat, maxBank);
            rows[BlockedRow].label.text = string.Format(UiText.StarGoalBlockedFormat, maxBlocked);
            countW = 0f;
            foreach (var (row, max) in new[] { (BankRow, maxBank), (BlockedRow, maxBlocked) })
            {
                var c = rows[row].count; c.fontSize = Mathf.RoundToInt(CountFont);
                c.text = string.Format(UiText.StarCountFormat, Shown(max, max, true), max);   // chuỗi dài nhất có thể ("9+/n" hoặc n/n)
                countW = Mathf.Max(countW, c.preferredWidth);
            }
            float need = 0f;
            for (int i = 0; i < 3; i++)
            {
                var l = rows[i].label; l.fontSize = Mathf.RoundToInt(LabelFont);
                need = Mathf.Max(need, TextX + l.preferredWidth + RightPad + (i == WinRow ? 0f : CountGap + countW));
            }
            baseWidth = Mathf.Clamp(Mathf.Ceil(need) + 6f, MinW, MaxW);   // +6: font động đo hơi khác nhau giữa các cỡ Canvas
            if (rt != null) Layout(k);
        }

        // Đặt kích thước/vị trí/cỡ chữ theo hệ số k (không dùng localScale: chữ động sẽ bị phóng mờ thay vì dựng lại sắc nét).
        void Layout(float scale)
        {
            k = scale;
            float w = baseWidth * k;
            rt.sizeDelta = new Vector2(w, Height * k);
            for (int i = 0; i < 3; i++)
            {
                var r = rows[i];
                r.rt.anchoredPosition = new Vector2(r.rt.anchoredPosition.x, -(Pad + i * RowH) * k); r.rt.sizeDelta = new Vector2(w, RowH * k);
                foreach (var ic in new[] { r.star, r.cross }) { ic.rectTransform.anchoredPosition = new Vector2(IconX * k, 0f); ic.rectTransform.sizeDelta = new Vector2(IconSize * k, IconSize * k); }
                Edge(r.label.rectTransform, TextX * k, -(i == WinRow ? RightPad : RightPad + CountGap + countW) * k);   // chữ dài thì SetLabel thu cỡ cho vừa 1 dòng
                if (r.count == null) continue;
                Edge(r.count.rectTransform, w - (RightPad + countW) * k, -RightPad * k);
                r.count.fontSize = Mathf.RoundToInt(CountFont * k);
            }
            foreach (var r in rows) SetLabel(r.label, r.label.text);
            lastBank = lastBlocked = -1;   // Show cập nhật lại 2 số đếm
        }

        // Đặt chữ rồi thu cỡ (28 -> tối thiểu 18) cho vừa chiều rộng dòng; không dùng bestFit vì chữ đổi số hay bị vẽ nhỏ/nhoè.
        void SetLabel(Text t, string text)
        {
            t.text = text;
            float maxW = t.rectTransform.rect.width;
            int size = Mathf.RoundToInt(LabelFont * k), min = Mathf.RoundToInt(18f * k);
            t.fontSize = size;
            while (size > min && t.preferredWidth > maxW) { size -= 2; t.fontSize = size; }
        }

        static Image NewIcon(string name, Transform parent, Sprite s, Color c)
        {
            var im = UiArt.NewImage(name, parent, s, c);
            im.rectTransform.anchorMin = im.rectTransform.anchorMax = im.rectTransform.pivot = new Vector2(0, 0.5f);
            return im;
        }

        static void Edge(RectTransform t, float left, float right)
        {
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
            t.offsetMin = new Vector2(left, 0f); t.offsetMax = new Vector2(right, 0f);
        }

        public void Hide() { gameObject.SetActive(false); }

        // Màn mới: đặt ngưỡng + chữ ngay, lần Show kế tiếp đặt trạng thái ngay, không lắc.
        public void Begin(int maxBank, int maxBlocked) { fresh = true; Configure(maxBank, maxBlocked); }

        // right/top = khoảng cách từ mép phải/trên Canvas tới mép phải/trên bảng (px Canvas); GameController chọn chỗ không đè HUD/hộp hướng dẫn.
        public void Show(int maxBank, int maxBlocked, RunStats s, float right, float top, float scale = 1f)
        {
            gameObject.SetActive(true);
            if (maxBank != lastMaxBank || maxBlocked != lastMaxBlocked) Configure(maxBank, maxBlocked);
            if (!Mathf.Approximately(scale, k)) Layout(scale);
            rt.anchoredPosition = new Vector2(-right, -top);
            var cs = ((RectTransform)rt.parent).rect.size;
            if (cs != lastCanvasSize)   // đổi cỡ/xoay màn hình: dựng lại chữ cho đúng độ phân giải mới (chữ động chỉ tự dựng lại khi nội dung đổi)
            {
                lastCanvasSize = cs;
                Configure(maxBank, maxBlocked);   // đo lại chữ ở độ phân giải mới (bề rộng ôm chữ)
                graphics ??= GetComponentsInChildren<Graphic>(true);
                foreach (var g in graphics) g.SetAllDirty();
            }
            if (s.MaxBank != lastBank) { rows[BankRow].count.text = string.Format(UiText.StarCountFormat, Shown(s.MaxBank, maxBank), maxBank); lastBank = s.MaxBank; }
            if (s.BlockedTaps != lastBlocked) { rows[BlockedRow].count.text = string.Format(UiText.StarCountFormat, Shown(s.BlockedTaps, maxBlocked), maxBlocked); lastBlocked = s.BlockedTaps; }
            SetFailed(rows[BankRow], !s.BankOk(maxBank));
            SetFailed(rows[BlockedRow], !s.BlockedOk(maxBlocked));
            fresh = false;
        }

        // Số đếm hiển thị: chạm bị chặn không có trần ("41/2" tràn đè nhãn): quá 9 (hoặc quá ngưỡng nếu ngưỡng >= 9) thì ghi "9+". widest = chuỗi rộng nhất, dùng để đo bề rộng.
        static string Shown(int n, int max, bool widest = false)
        {
            int cap = Mathf.Max(9, max);
            return widest || n > cap ? cap + "+" : n.ToString();
        }

        void SetFailed(Row r, bool failed)
        {
            if (r.failed == failed) return;
            r.failed = failed;
            r.t = fresh || !failed ? ShakeTime : 0f;   // chỉ lắc khi vừa trượt giữa lúc chơi
            r.star.gameObject.SetActive(!failed);
            r.cross.gameObject.SetActive(failed);
            r.count.color = failed ? UiTheme.Red : UiTheme.Gold;
            r.group.alpha = failed ? 0.5f : 1f;
            r.rt.anchoredPosition = new Vector2(0f, r.rt.anchoredPosition.y);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = BankRow; i <= BlockedRow; i++)
            {
                var r = rows[i];
                if (r.t >= ShakeTime) continue;
                r.t = Mathf.Min(r.t + dt, ShakeTime);
                float k = r.t / ShakeTime;
                r.rt.anchoredPosition = new Vector2(Mathf.Sin(k * 40f) * 12f * (1f - k), r.rt.anchoredPosition.y);
                r.group.alpha = Mathf.Lerp(1f, 0.5f, Mathf.Min(1f, k * 3f));
                r.cross.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, Ease.OutCubic(Mathf.Min(1f, k * 3f)));
            }
        }
    }
}
