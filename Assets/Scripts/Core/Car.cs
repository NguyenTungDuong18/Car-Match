using System.Collections.Generic;
using UnityEngine;

namespace CarMatch.Core
{
    // Bất biến: GameState.Clone() chia sẻ Car an toàn.
    public sealed class Car
    {
        public int Id { get; }
        public Vector2Int Tail { get; }
        public Direction Dir { get; }
        public int Length { get; }
        public string Color { get; }

        public Car(int id, Vector2Int tail, Direction dir, int length, string color)
        {
            Id = id; Tail = tail; Dir = dir; Length = length; Color = color;
        }

        // Từ đuôi tới mũi.
        public IEnumerable<Vector2Int> Cells()
        {
            var step = Directions.Step(Dir);
            for (int i = 0; i < Length; i++) yield return Tail + step * i;
        }

        public Vector2Int Nose => Tail + Directions.Step(Dir) * (Length - 1);
    }
}
