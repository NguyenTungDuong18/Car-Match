using UnityEngine;
using CarMatch.Core;

namespace CarMatch.Game
{
    // Dựng bãi đỗ (nhựa đường + vạch ô) + bãi chờ + cảnh vật quanh và đổi tọa độ ô -> thế giới.
    // Thế giới: x = cột, z = hàng (y lưới tăng = z tăng = xa camera), y = chiều cao. Bãi chờ nằm ở z âm (gần camera).
    public class BoardView
    {
        readonly GameConfig cfg;
        readonly System.Collections.Generic.List<Mesh> ownedMeshes;
        public readonly int Width, Height, BankSize;
        readonly float bankZ, bankDepth, centerX;
        public Bounds Bounds { get; private set; }
        // Tâm làn đường vòng (xe chạy dọc các đường này) + làn dịch vụ giữa bàn và bãi chờ (cho xe hướng Down).
        public float RoadLeftX { get; private set; }
        public float RoadRightX { get; private set; }
        public float RoadBackZ { get; private set; }
        public float RoadFrontZ { get; private set; }
        public float ServiceLaneZ { get; private set; }

        public BoardView(Transform parent, LevelData level, GameConfig cfg, MaterialCache mats)
        {
            this.cfg = cfg;
            Width = level.width; Height = level.height; BankSize = level.bankSize;
            float cs = cfg.cellSize;
            int maxLen = 2;
            foreach (var c in level.cars) if (c.length > maxLen) maxLen = c.length;

            bankDepth = maxLen * cs * cfg.bankCarScale + 0.3f * cs;
            bankZ = -(cs * 0.5f + cfg.bankOffsetFromBoard + bankDepth * 0.5f);
            centerX = (Width - 1) * 0.5f * cs;
            float m = cfg.floorMargin, th = cfg.floorThickness;

            var root = new GameObject("Board").transform;
            root.SetParent(parent, false);

            // Vùng bãi đỗ (bàn + bãi chờ) = vùng camera phải thấy.
            float bankW = BankSize * cfg.bankSlotSpacing;
            float left = Mathf.Min(-cs * 0.5f - m, centerX - bankW * 0.5f - m);
            float right = Mathf.Max((Width - 0.5f) * cs + m, centerX + bankW * 0.5f + m);
            float back = (Height - 0.5f) * cs + m;
            float front = bankZ - bankDepth * 0.5f - m * 0.5f;

            // Nền nhựa đường; mặt trên ở y = tileHeight (đáy bánh xe đứng ở đây).
            float top = cfg.tileHeight, lh = 0.012f, lw = 0.05f;
            var line = mats.Get(cfg.lineColor);
            Prim.Cube(root, "Lot", new Vector3((left + right) / 2, top - th / 2, (front + back) / 2),
                new Vector3(right - left, th, back - front), mats.Get(cfg.asphaltColor));

            // Bàn chơi: vạch sơn trắng chia ô (Width+1 vạch dọc, Height+1 vạch ngang).
            float ly = top + lh / 2, boardCz = (Height - 1) * 0.5f * cs;
            for (int x = 0; x <= Width; x++)
                Prim.Cube(root, "LineV", new Vector3((x - 0.5f) * cs, ly, boardCz), new Vector3(lw, lh, Height * cs + lw), line);
            for (int y = 0; y <= Height; y++)
                Prim.Cube(root, "LineH", new Vector3(centerX, ly, (y - 0.5f) * cs), new Vector3(Width * cs + lw, lh, lw), line);

            // Bãi chờ: làn đỗ sáng hơn một chút, viền + vạch chia từng chỗ.
            Prim.Cube(root, "BankLane", new Vector3(centerX, top + 0.003f, bankZ), new Vector3(bankW + 0.1f, 0.006f, bankDepth + 0.1f),
                mats.Get(Color.Lerp(cfg.asphaltColor, cfg.lineColor, 0.1f)));
            for (int i = 0; i <= BankSize; i++)
                Prim.Cube(root, "BankLineV", new Vector3(centerX + (i - BankSize * 0.5f) * cfg.bankSlotSpacing, ly + 0.003f, bankZ),
                    new Vector3(lw, lh, bankDepth), line);
            for (int s = -1; s <= 1; s += 2)
                Prim.Cube(root, "BankLineH", new Vector3(centerX, ly + 0.003f, bankZ + s * bankDepth * 0.5f), new Vector3(bankW + lw, lh, lw), line);

            ownedMeshes = SceneryView.Build(root, cfg, mats, left, right, front, back);
            RoadLeftX = left - SceneryView.LaneInset; RoadRightX = right + SceneryView.LaneInset;
            RoadBackZ = back + SceneryView.LaneInset; RoadFrontZ = front - SceneryView.LaneInset;
            ServiceLaneZ = -(cs * 0.5f + cfg.bankOffsetFromBoard * 0.5f);

            var b = new Bounds(new Vector3((left + right) / 2, 0.5f, (back + front) / 2),
                new Vector3(right - left, 1f, back - front));
            b.Expand(new Vector3(cfg.cameraPadding * 2f, 0f, cfg.cameraPadding * 2f));
            // Đường phía trước (xe lái vào bãi chờ) phải nằm trong khung; đường hai bên KHÔNG nới vì làm bàn nhỏ đi quá nhiều.
            b.Encapsulate(new Vector3(b.center.x, 0.5f, RoadFrontZ - 0.5f));
            Bounds = b;
        }

        // Gọi khi dọn màn (sau Destroy gốc view): mesh gộp của static batching không tự mất theo GameObject.
        public void DestroyOwnedMeshes()
        {
            foreach (var m in ownedMeshes) if (m != null) Object.Destroy(m);
            ownedMeshes.Clear();
        }

        public Vector3 CellToWorld(Vector2Int c) => new Vector3(c.x * cfg.cellSize, 0f, c.y * cfg.cellSize);

        public Vector3 BankSlot(int i) =>
            new Vector3(centerX + (i - (BankSize - 1) * 0.5f) * cfg.bankSlotSpacing, 0f, bankZ);

        public static Vector3 DirToWorld(Direction d)
        {
            var s = Directions.Step(d);
            return new Vector3(s.x, 0f, s.y);
        }

        public static float YawOf(Direction d)
        {
            switch (d)
            {
                case Direction.Up: return 0f;
                case Direction.Right: return 90f;
                case Direction.Down: return 180f;
                default: return 270f;
            }
        }

        // Số ô trống từ sau mũi xe tới mép lưới theo hướng xe.
        public int CellsToEdge(Car car)
        {
            switch (car.Dir)
            {
                case Direction.Up: return Height - 1 - car.Nose.y;
                case Direction.Down: return car.Nose.y;
                case Direction.Right: return Width - 1 - car.Nose.x;
                default: return car.Nose.x;
            }
        }
    }
}
