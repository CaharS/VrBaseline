using UnityEngine;

namespace VrBaseline.Authoring
{
    // The lines things snap to, around whatever is being moved. They belong to the world and fade out.
    public static class EditGrid
    {
        const int Lines = 14;
        // Lines closer together than this, as seen by the eye, would only be a haze.
        const float ClosestLines = 0.015f;
        // Most of what is right behind the thing cannot be seen, so there has to be enough around it.
        const float Room = 2.5f;

        static readonly int[] s_Multiples = { 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000 };
        static readonly Color32 s_Color = new Color32(6, 40, 165, 235);

        // At is on the plane, which is across the axis called normal. Reach: how far the thing extends around it.
        public static void Draw(EditOverlay overlay, Vector3 eye, Vector3 at, int normal, float reach, float step)
        {
            float cell = CellFor(step, Vector3.Distance(eye, at), reach);
            int first = normal == 0 ? 1 : 0;
            int second = normal == 2 ? 1 : 2;
            Rule(overlay, at, first, second, cell);
            Rule(overlay, at, second, first, cell);
        }

        // The upright side of a box behind which the grid stands while the box goes up and down: of those facing
        // away from the eye the one that looks wider. Half is half the size of the box, look goes from the eye to it.
        public static Vector3 SideBehind(Vector3 look, Vector3 half) => Mathf.Abs(look.x) * half.z > Mathf.Abs(look.z) * half.x
            ? new Vector3(Mathf.Sign(look.x), 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(look.z));

        // Half the size along the axes of the world of a box that is turned.
        public static Vector3 HalfSize(Vector3 extents, Quaternion rotation)
        {
            Vector3 x = rotation * new Vector3(extents.x, 0f, 0f);
            Vector3 y = rotation * new Vector3(0f, extents.y, 0f);
            Vector3 z = rotation * new Vector3(0f, 0f, extents.z);
            return new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        }

        // Every line, or only each second, fifth and so on.
        public static float CellFor(float step, float distance, float reach)
        {
            float cell = step;
            for (int i = 0; i < s_Multiples.Length; i++)
            {
                cell = step * s_Multiples[i];
                if (cell >= distance * ClosestLines && cell * Lines >= reach * Room)
                    break;
            }
            return cell;
        }

        // Lines in the direction of one axis, side by side along the other.
        static void Rule(EditOverlay overlay, Vector3 at, int along, int across, float cell)
        {
            float middle = Mathf.Round(at[across] / cell);
            float radius = cell * (Lines + 0.5f);
            for (int i = -Lines; i <= Lines; i++)
            {
                Vector3 centre = at;
                centre[across] = (middle + i) * cell;
                float beside = Mathf.Abs(centre[across] - at[across]) / radius;
                if (beside >= 1f)
                    continue;
                float half = radius * Mathf.Sqrt(1f - beside * beside);
                Color32 color = s_Color;
                color.a = (byte)(color.a * (1f - beside * beside));
                Vector3 end = centre;
                end[along] += half;
                overlay.AddFading(centre, end, color);
                end[along] -= 2f * half;
                overlay.AddFading(centre, end, color);
            }
        }
    }
}
