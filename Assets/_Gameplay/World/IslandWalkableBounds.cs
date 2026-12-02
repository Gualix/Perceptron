using UnityEngine;

namespace Perceptron.Gameplay.World
{
    /// <summary>
    /// Exact 2D convex polygon walkable boundary in local Diorama_WorldRoot XZ space (zero GC).
    /// Ensures Mito always stays strictly on the green floating island surface without square walls.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IslandWalkableBounds : MonoBehaviour
    {
        [SerializeField] private string islandDisplayName = "PLAZA DE LA CIENCIA";
        [SerializeField] private Vector2 minBoundsXZ = new Vector2(-9f, -9f);
        [SerializeField] private Vector2 maxBoundsXZ = new Vector2(9f, 9f);
        [SerializeField] private Vector2[] walkablePolygonXZ;
        [SerializeField] private float groundY;

        public string IslandDisplayName => islandDisplayName;
        public Vector2[] WalkablePolygonXZ => walkablePolygonXZ;
        public bool HasPolygonBounds => walkablePolygonXZ != null && walkablePolygonXZ.Length >= 3;
        public float GroundY => groundY;

        public void ConfigurePolygon(string displayName, Vector2[] convexPolygonXZ, float baseGroundY = 0f)
        {
            islandDisplayName = displayName;
            groundY = baseGroundY;

            if (convexPolygonXZ == null || convexPolygonXZ.Length < 3)
            {
                walkablePolygonXZ = null;
                return;
            }

            float area2 = 0f;
            int n = convexPolygonXZ.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = convexPolygonXZ[i];
                Vector2 b = convexPolygonXZ[(i + 1) % n];
                area2 += a.x * b.y - b.x * a.y;
            }

            walkablePolygonXZ = new Vector2[n];
            Vector2 minP = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 maxP = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = area2 < 0f ? convexPolygonXZ[n - 1 - i] : convexPolygonXZ[i];
                walkablePolygonXZ[i] = v;
                if (v.x < minP.x) minP.x = v.x;
                if (v.y < minP.y) minP.y = v.y;
                if (v.x > maxP.x) maxP.x = v.x;
                if (v.y > maxP.y) maxP.y = v.y;
            }
            minBoundsXZ = minP;
            maxBoundsXZ = maxP;
        }

        public Vector2 ClampPointToWalkableXZ(Vector2 pointXZ, out bool wasClamped)
        {
            if (walkablePolygonXZ != null && walkablePolygonXZ.Length >= 3)
            {
                if (IsInsideConvexCcw(pointXZ, walkablePolygonXZ))
                {
                    wasClamped = false;
                    return pointXZ;
                }
                wasClamped = true;
                return ProjectOntoPerimeter(pointXZ, walkablePolygonXZ);
            }

            float cx = Mathf.Clamp(pointXZ.x, minBoundsXZ.x, maxBoundsXZ.x);
            float cz = Mathf.Clamp(pointXZ.y, minBoundsXZ.y, maxBoundsXZ.y);
            wasClamped = Mathf.Abs(cx - pointXZ.x) > 0.0005f || Mathf.Abs(cz - pointXZ.y) > 0.0005f;
            return new Vector2(cx, cz);
        }

        private static bool IsInsideConvexCcw(Vector2 p, Vector2[] poly)
        {
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % n];
                float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                if (cross < -0.0001f) return false;
            }
            return true;
        }

        private static Vector2 ProjectOntoPerimeter(Vector2 p, Vector2[] poly)
        {
            Vector2 best = poly[0];
            float bestDistSq = float.MaxValue;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % n];
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 0.000001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                Vector2 proj = a + ab * t;
                float dSq = (p - proj).sqrMagnitude;
                if (dSq < bestDistSq) { bestDistSq = dSq; best = proj; }
            }
            return best;
        }
    }
}
