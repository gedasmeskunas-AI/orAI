using System.Drawing;

namespace OrAI;

internal static class Coverage
{
    // Subtract opaque windows from the monitor's work area, including tiled layouts.
    internal static bool Covered(Rectangle screen, IEnumerable<Rectangle> windows)
    {
        var visible = new List<Rectangle> { screen };
        foreach (var w in windows)
        {
            for (int i = visible.Count - 1; i >= 0; i--)
            {
                var r = visible[i];
                var overlap = Rectangle.Intersect(w, r);
                if (overlap.Width <= 0 || overlap.Height <= 0) continue;
                visible.RemoveAt(i);
                if (r.Left < overlap.Left) visible.Add(Rectangle.FromLTRB(r.Left, r.Top, overlap.Left, r.Bottom));
                if (r.Right > overlap.Right) visible.Add(Rectangle.FromLTRB(overlap.Right, r.Top, r.Right, r.Bottom));
                if (r.Top < overlap.Top) visible.Add(Rectangle.FromLTRB(overlap.Left, r.Top, overlap.Right, overlap.Top));
                if (r.Bottom > overlap.Bottom) visible.Add(Rectangle.FromLTRB(overlap.Left, overlap.Bottom, overlap.Right, r.Bottom));
            }
            if (visible.Count == 0) return true;
        }
        return false;
    }
}
