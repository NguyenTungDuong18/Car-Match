using UnityEngine;

namespace CarMatch.Core
{
    public enum Direction { Up, Down, Left, Right }

    public static class Directions
    {
        // y tăng lên trên, ô (0,0) ở góc dưới-trái.
        public static Vector2Int Step(Direction d)
        {
            switch (d)
            {
                case Direction.Up: return new Vector2Int(0, 1);
                case Direction.Down: return new Vector2Int(0, -1);
                case Direction.Left: return new Vector2Int(-1, 0);
                default: return new Vector2Int(1, 0);
            }
        }

        public static bool TryParse(string s, out Direction d) =>
            System.Enum.TryParse(s, true, out d) && System.Enum.IsDefined(typeof(Direction), d)
            && !int.TryParse(s, out _);
    }
}
