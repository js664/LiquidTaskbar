using System;
using System.Drawing;
class Tests
{
    static void Check(bool valid, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        if (!valid)
            throw new Exception("Test failed at line "+line);
    }
    static void Main()
    {
        var prefs = new Preferences();
        prefs.Validate();
        bool flyout;
        prefs.Visible.Enabled = true;
        prefs.Visible.Mode = "Normal";
        prefs.Battery.Enabled = true;
        Check(States.ShellStyle(prefs, "SearchHost", "", prefs.Desktop, out flyout) == prefs.Desktop && flyout);
        Check(States.ShellStyle(prefs, "SearchHost", "", prefs.Visible, out flyout) == prefs.Visible);
        Check(States.ShellStyle(prefs, "SearchApp", "", null, out flyout) == prefs.Desktop && flyout);
        Check(States.ShellStyle(prefs, "searchui", "", null, out flyout) == prefs.Desktop && flyout);
        Check(!States.IsSearch("SearchIndexer"));
        prefs.Search.Enabled = true;
        Check(States.ShellStyle(prefs, "SearchHost", "", prefs.Desktop, out flyout) == prefs.Search);
        Check(States.ShellStyle(prefs, "explorer", "CabinetWClass", prefs.Desktop, out flyout) == null && !flyout);
        prefs = new Preferences();
        Check(prefs.Desktop.Material() == Finish.LiquidGlass && !prefs.Maximized.Enabled);
        Check(prefs.Glow && prefs.Refraction);
        var rule = new Rule { Process = "Example.exe", Title = "untitled", ClassName = "Test" };
        Check(rule.Matches("example", "UNTITLED - Editor", "Test"));
        Check(!rule.Matches("other", "Untitled", "Test"));
        Check(!new Rule().Matches("s", "", ""));
        foreach (Finish mode in Enum.GetValues(typeof(Finish)))
            Check(new Style { Mode = mode.ToString() }.Material() == mode);
        var size = new Size(1920, 48);
        var boxes = Glass.Groups(size, 298, 1623, 158, 1694);
        Check(Glass.GlassTint(unchecked((int)0x80202934), 0).A == 0);
        Check(Glass.GlassTint(0, 100).A == 255);
        Check(prefs.Tint == Preferences.DefaultTint);
        prefs.Tint = 400;
        prefs.Validate();
        Check(prefs.Tint == 100);
        prefs.Tint = -1;
        prefs.Validate();
        Check(prefs.Tint == 0);
        Check(Glass.Groups(size, 160, 1692, 158, 1694) [0].Contains(160, 24));
        Check(!prefs.SingleBar && !prefs.HideWidgets);
        var single = Glass.SingleGroup(size);
        Check(single.Count == 1 && single[0] == new Rectangle(3, 3, 1914, 42));
        Check(Refraction.Bend(0, 10, 8) > Refraction.Bend(.5, 10, 8) && Refraction.Bend(1, 10, 8) == 0);
        foreach (var groups in new[] { boxes, single })
        {
            var map = Refraction.Map(size, groups);
            Check(map[0] == 0);
            foreach (var box in groups)
            {
                int middle = box.Left + box.Width / 2;
                Check(map[(box.Top + 1) * size.Width + middle] / size.Width > box.Top + 1);
                Check(map[24 * size.Width + box.Left + 1] % size.Width > box.Left + 1);
                Check(map[(box.Bottom - 2) * size.Width + middle] / size.Width < box.Bottom - 2);
                Check(map[24 * size.Width + middle] == 24 * size.Width + middle);
            }
            foreach (var k in map)
                Check(k == 0 || (k >= size.Width && k < map.Length - size.Width));
        }
        var area = new Rectangle(0, 1032, 1920, 48);
        var empty = new System.Collections.Generic.List<Rectangle>();
        Check(Glass.ChooseLayout(area, empty, area, boxes) == boxes);
        Check(Glass.ChooseLayout(area, empty, new Rectangle(0, 720, 1280, 48), boxes).Count == 0);
        Check(Glass.ChooseLayout(area, boxes, area, empty) == boxes);
        Check(Glass.ChooseLayout(area, empty, area, null).Count == 0);
        Check(boxes.Count == 3 && boxes[1].Contains(320, 24) && boxes[2].Contains(1880, 24));
        Check(Glass.Groups(size, 280, 1300, 0, 1650).Count == 2);
        Check(Glass.Groups(size, 0, 1300, 0, 1660).Count == 2);
        Check(Glass.Groups(size, int.MaxValue, 0, 0, 1920).Count == 0);
        using (var image = Optics.Make(size, boxes))
        {
            foreach (var b in boxes)
            {
                Check(image.GetPixel(b.X, b.Y).A == 0);
                Check(image.GetPixel(b.X + b.Width / 2, 24).A <= 2);
                Check(image.GetPixel(b.X + b.Width / 2, b.Y).A > 0);
            }
        }
        foreach (int dpi in new[] { 1, 2, 3 })
        {
            for (int i = 1; i <= 200; i++)
            {
                var list =
                    Glass.Groups(new Size(1920 * dpi, 48 * dpi), i * dpi, (1800 - i) * dpi, 120 * dpi, 1780 * dpi);
                int last = 0;
                foreach (var b in list)
                {
                    Check(b.Width >= b.Height && b.X > last && b.Right <= 1920 * dpi);
                    last = b.Right;
                }
            }
        }
        double x = 0, v = 0;
        foreach (double target in new[] { 1.0, 0.0 })
        {
            for (int i = 0; i < 80; i++)
            {
                Optics.Step(ref x, ref v, target, .016);
                Check(x >= 0 && x <= 1);
            }
            Check(x == target && v == 0);
        }
        Console.WriteLine("Passed Glisse lens maps, layouts, recovery, profiles, rules, DPI, mask and spring tests.");
    }
}
