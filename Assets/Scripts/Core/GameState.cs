using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CarMatch.Core
{
    public enum GameStatus { Playing, Won, Lost }
    public enum TapOutcome { Exited, Blocked, Invalid, GameOver }

    public class TapResult
    {
        public TapOutcome Outcome;
        public Car Car;
        public int BankIndex = -1;                       // vị trí xe đậu trong bãi = luôn cuối hàng (số xe trong bãi trước khi vào), TRƯỚC khi xóa match
        public List<Car> Matched = new List<Car>();      // 3 xe bị xóa (rỗng nếu không match)
        public Car Blocker;                              // xe chặn đầu tiên trên đường đi (null nếu bị rào chặn)
        public Vector2Int BlockCell;                     // ô bị chặn (ô của Blocker hoặc ô rào)
        public bool BlockedByBarrier;                    // bị rào đang đóng chặn (Blocker = null)
        public List<Vector2Int> OpenedBarriers = new List<Vector2Int>();   // ô các rào vừa mở sau lượt chạm này
        public int[] BankOrderAfter = Array.Empty<int>();
        public GameStatus StatusAfter;
    }

    // Rào còn đóng. OpensAfter = 0 nghĩa là rào vĩnh viễn.
    public readonly struct BarrierInfo
    {
        public readonly Vector2Int Cell;
        public readonly int OpensAfter;
        public BarrierInfo(Vector2Int cell, int opensAfter) { Cell = cell; OpensAfter = opensAfter; }
        public bool Permanent => OpensAfter <= 0;
    }

    public class GameState
    {
        public const int MatchCount = 3;

        readonly List<Car> _board;
        readonly List<Car> _bank;
        readonly List<BarrierInfo> _barriers;   // chỉ các rào còn đóng

        public int Width { get; }
        public int Height { get; }
        public int BankSize { get; }
        public GameStatus Status { get; private set; }
        public IReadOnlyList<Car> BoardCars => _board;
        public IReadOnlyList<Car> Bank => _bank;
        public int ClearedSets { get; private set; }                  // số bộ 3 đã xóa
        public IReadOnlyList<BarrierInfo> Barriers => _barriers;      // rào còn đóng

        // Số bộ 3 còn phải xóa để rào mở (rào vĩnh viễn: -1).
        public int SetsLeft(BarrierInfo b) => b.Permanent ? -1 : System.Math.Max(0, b.OpensAfter - ClearedSets);

        public GameState(LevelData level)
        {
            level.Normalize();
            Width = level.width; Height = level.height; BankSize = level.bankSize;
            _board = new List<Car>();
            _bank = new List<Car>();
            _barriers = new List<BarrierInfo>();
            foreach (var o in level.obstacles) _barriers.Add(new BarrierInfo(new Vector2Int(o.x, o.y), o.opensAfter));
            for (int i = 0; i < level.cars.Length; i++)
            {
                var c = level.cars[i];
                if (!Directions.TryParse(c.dir, out var dir))
                    throw new ArgumentException($"Xe {i}: dir không hợp lệ '{c.dir}'");
                _board.Add(new Car(i, new Vector2Int(c.x, c.y), dir, c.length, c.color));
            }
            Status = _board.Count == 0 ? GameStatus.Won : GameStatus.Playing;
        }

        GameState(GameState o)
        {
            Width = o.Width; Height = o.Height; BankSize = o.BankSize; Status = o.Status;
            _board = new List<Car>(o._board);
            _bank = new List<Car>(o._bank);
            _barriers = new List<BarrierInfo>(o._barriers);
            ClearedSets = o.ClearedSets;
        }

        public GameState Clone() => new GameState(this);

        public Car GetCarAt(Vector2Int cell)
        {
            foreach (var car in _board)
                foreach (var c in car.Cells())
                    if (c == cell) return car;
            return null;
        }

        Car FindOnBoard(int id) => _board.FirstOrDefault(c => c.Id == id);

        // Tìm vật chặn đầu tiên trên đường (xe hoặc rào đang đóng). false nếu đường tới mép lưới trống.
        bool FindBlock(Car car, out Car blocker, out Vector2Int cell, out bool barrier)
        {
            var step = Directions.Step(car.Dir);
            cell = car.Nose + step;
            blocker = null; barrier = false;
            while (cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height)
            {
                foreach (var b in _barriers) if (b.Cell == cell) { barrier = true; return true; }
                blocker = GetCarAt(cell);
                if (blocker != null) return true;
                cell += step;
            }
            return false;
        }

        public bool CanExit(int carId)
        {
            var car = FindOnBoard(carId);
            return car != null && !FindBlock(car, out _, out _, out _);
        }

        public TapResult TryTap(int carId)
        {
            var r = new TapResult { StatusAfter = Status, BankOrderAfter = _bank.Select(c => c.Id).ToArray() };
            if (Status != GameStatus.Playing) { r.Outcome = TapOutcome.GameOver; return r; }

            var car = FindOnBoard(carId);
            if (car == null) { r.Outcome = TapOutcome.Invalid; return r; }
            r.Car = car;

            if (FindBlock(car, out var blocker, out var cell, out bool barrier))
            {
                r.Outcome = TapOutcome.Blocked; r.Blocker = blocker; r.BlockCell = cell; r.BlockedByBarrier = barrier;
                return r;
            }

            _board.Remove(car);
            // Luôn đậu ở cuối hàng, sát xe cuối cùng; không xe nào bị dịch chỗ.
            int idx = _bank.Count;
            _bank.Add(car);
            r.BankIndex = idx;

            if (_bank.Count(c => c.Color == car.Color) >= MatchCount)
            {
                r.Matched = _bank.Where(c => c.Color == car.Color).ToList();
                _bank.RemoveAll(c => c.Color == car.Color);
                ClearedSets++;
                for (int i = _barriers.Count - 1; i >= 0; i--)
                    if (!_barriers[i].Permanent && ClearedSets >= _barriers[i].OpensAfter)
                    {
                        r.OpenedBarriers.Insert(0, _barriers[i].Cell);
                        _barriers.RemoveAt(i);
                    }
            }

            if (_board.Count == 0 && _bank.Count == 0) Status = GameStatus.Won;
            else if (_bank.Count >= BankSize) Status = GameStatus.Lost;

            r.Outcome = TapOutcome.Exited;
            r.StatusAfter = Status;
            r.BankOrderAfter = _bank.Select(c => c.Id).ToArray();
            return r;
        }
    }
}
