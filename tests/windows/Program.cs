using System.Drawing;
using OrAI;

var area = new Rectangle(-1920, 0, 1920, 1040);
var left = new Rectangle(-1920, 0, 960, 1040);
var right = new Rectangle(-960, 0, 960, 1040);

void Check(string name, bool expected, params Rectangle[] windows)
{
    if (Coverage.Covered(area, windows) != expected) throw new Exception(name);
    Console.WriteLine($"PASS {name}");
}
Check("Visible desktop", false);
Check("Maximized window excluding taskbar", true, area);
Check("Window on a different monitor", false, new Rectangle(0, 0, 1920, 1080));
Check("Two snapped windows", true, left, right);
Check("One pixel exposed", false, left, right with { X = -959 });
Check("Overlapping windows", false, left, left);
Check("Fullscreen across monitors", true, new Rectangle(-2000, -100, 4000, 1300));
Check("Four quadrants", true, left, right with { Height = 520 }, right with { Y = 520 }, left);
