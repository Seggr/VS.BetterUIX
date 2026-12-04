using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BetterUIX.Controls.Core;

/// <summary>Kind of one absolute path command produced by <see cref="UixSvgPath"/>.</summary>
public enum UixPathOp
{
    MoveTo,
    LineTo,

    /// <summary>Cubic Bezier: control 1 (X1, Y1), control 2 (X2, Y2), end (X, Y).</summary>
    CubicTo,
    Close,

    /// <summary>A full circle centred on (X, Y) with radius X1 (SVG <c>&lt;circle&gt;</c>).</summary>
    Circle,
}

/// <summary>One absolute path command in view-box units.</summary>
public readonly record struct UixPathCommand(UixPathOp Op, double X, double Y, double X1 = 0, double Y1 = 0, double X2 = 0, double Y2 = 0);

/// <summary>
/// Pure SVG icon parser: turns the playground's icon bodies (<c>&lt;path d=".."/&gt;</c>,
/// <c>&lt;circle cx cy r/&gt;</c>, <c>&lt;rect x y width height rx/&gt;</c>) into absolute
/// move / line / cubic / close commands, so Cairo can stroke them. Supports every path command
/// (M L H V C S Q T A Z, absolute and relative); quadratics become cubics and elliptical arcs are
/// converted to cubic segments of at most 90 degrees. No GL or Cairo.
/// </summary>
public static class UixSvgPath
{
    private static readonly Regex ElementPattern = new(@"<(path|circle|rect)\b([^>]*)/?>", RegexOptions.Compiled);
    private static readonly Regex AttributePattern = new(@"([\w-]+)\s*=\s*""([^""]*)""", RegexOptions.Compiled);

    /// <summary>Parses an icon body made of path / circle / rect elements into commands.</summary>
    public static IReadOnlyList<UixPathCommand> ParseIcon(string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        var result = new List<UixPathCommand>();
        foreach (Match element in ElementPattern.Matches(body))
        {
            var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match a in AttributePattern.Matches(element.Groups[2].Value))
            {
                attributes[a.Groups[1].Value] = a.Groups[2].Value;
            }
            switch (element.Groups[1].Value)
            {
                case "path":
                    if (attributes.TryGetValue("d", out string? d))
                    {
                        result.AddRange(Parse(d));
                    }
                    break;
                case "circle":
                    result.Add(new UixPathCommand(UixPathOp.Circle, Number(attributes, "cx"), Number(attributes, "cy"), Number(attributes, "r")));
                    break;
                case "rect":
                    result.AddRange(RoundedRect(
                        Number(attributes, "x"), Number(attributes, "y"),
                        Number(attributes, "width"), Number(attributes, "height"),
                        Number(attributes, "rx")));
                    break;
            }
        }
        return result;
    }

    private static double Number(Dictionary<string, string> attributes, string name)
        => attributes.TryGetValue(name, out string? s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0d;

    /// <summary>A rectangle with corner radius <paramref name="rx"/> as path commands (clockwise from the top-left).</summary>
    public static IReadOnlyList<UixPathCommand> RoundedRect(double x, double y, double width, double height, double rx)
    {
        double r = Math.Clamp(rx, 0d, Math.Min(width, height) / 2d);
        var d = string.Create(CultureInfo.InvariantCulture,
            $"M{x + r} {y}H{x + width - r}A{r} {r} 0 0 1 {x + width} {y + r}V{y + height - r}A{r} {r} 0 0 1 {x + width - r} {y + height}H{x + r}A{r} {r} 0 0 1 {x} {y + height - r}V{y + r}A{r} {r} 0 0 1 {x + r} {y}Z");
        return Parse(d);
    }

    /// <summary>Parses SVG path data into absolute commands. Malformed trailing data is ignored.</summary>
    public static IReadOnlyList<UixPathCommand> Parse(string d)
    {
        ArgumentNullException.ThrowIfNull(d);
        var result = new List<UixPathCommand>();
        var reader = new Reader(d);
        double cx = 0, cy = 0;          // current point
        double sx = 0, sy = 0;          // sub-path start
        double lcx = 0, lcy = 0;        // last control point (for S / T)
        char last = ' ';
        char command = ' ';
        while (true)
        {
            reader.SkipSeparators();
            if (reader.AtEnd)
            {
                break;
            }
            if (reader.PeekCommand(out char c))
            {
                command = c;
                reader.Advance();
            }
            else if (command == ' ')
            {
                break;
            }
            bool rel = char.IsLower(command);
            double ox = rel ? cx : 0, oy = rel ? cy : 0;
            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                {
                    if (!reader.TryNumbers(2, out double[] n))
                    {
                        return result;
                    }
                    cx = ox + n[0];
                    cy = oy + n[1];
                    sx = cx;
                    sy = cy;
                    result.Add(new UixPathCommand(UixPathOp.MoveTo, cx, cy));
                    // Further pairs after a moveto are implicit linetos.
                    command = rel ? 'l' : 'L';
                    break;
                }
                case 'L':
                {
                    if (!reader.TryNumbers(2, out double[] n))
                    {
                        return result;
                    }
                    cx = ox + n[0];
                    cy = oy + n[1];
                    result.Add(new UixPathCommand(UixPathOp.LineTo, cx, cy));
                    break;
                }
                case 'H':
                {
                    if (!reader.TryNumbers(1, out double[] n))
                    {
                        return result;
                    }
                    cx = ox + n[0];
                    result.Add(new UixPathCommand(UixPathOp.LineTo, cx, cy));
                    break;
                }
                case 'V':
                {
                    if (!reader.TryNumbers(1, out double[] n))
                    {
                        return result;
                    }
                    cy = oy + n[0];
                    result.Add(new UixPathCommand(UixPathOp.LineTo, cx, cy));
                    break;
                }
                case 'C':
                {
                    if (!reader.TryNumbers(6, out double[] n))
                    {
                        return result;
                    }
                    double x1 = ox + n[0], y1 = oy + n[1], x2 = ox + n[2], y2 = oy + n[3];
                    cx = ox + n[4];
                    cy = oy + n[5];
                    result.Add(new UixPathCommand(UixPathOp.CubicTo, cx, cy, x1, y1, x2, y2));
                    lcx = x2;
                    lcy = y2;
                    break;
                }
                case 'S':
                {
                    if (!reader.TryNumbers(4, out double[] n))
                    {
                        return result;
                    }
                    bool smooth = char.ToUpperInvariant(last) is 'C' or 'S';
                    double x1 = smooth ? 2 * cx - lcx : cx, y1 = smooth ? 2 * cy - lcy : cy;
                    double x2 = ox + n[0], y2 = oy + n[1];
                    cx = ox + n[2];
                    cy = oy + n[3];
                    result.Add(new UixPathCommand(UixPathOp.CubicTo, cx, cy, x1, y1, x2, y2));
                    lcx = x2;
                    lcy = y2;
                    break;
                }
                case 'Q':
                {
                    if (!reader.TryNumbers(4, out double[] n))
                    {
                        return result;
                    }
                    double qx = ox + n[0], qy = oy + n[1];
                    double ex = ox + n[2], ey = oy + n[3];
                    result.Add(QuadToCubic(cx, cy, qx, qy, ex, ey));
                    cx = ex;
                    cy = ey;
                    lcx = qx;
                    lcy = qy;
                    break;
                }
                case 'T':
                {
                    if (!reader.TryNumbers(2, out double[] n))
                    {
                        return result;
                    }
                    bool smooth = char.ToUpperInvariant(last) is 'Q' or 'T';
                    double qx = smooth ? 2 * cx - lcx : cx, qy = smooth ? 2 * cy - lcy : cy;
                    double ex = ox + n[0], ey = oy + n[1];
                    result.Add(QuadToCubic(cx, cy, qx, qy, ex, ey));
                    cx = ex;
                    cy = ey;
                    lcx = qx;
                    lcy = qy;
                    break;
                }
                case 'A':
                {
                    if (!reader.TryArc(out double rx, out double ry, out double rotation, out bool large, out bool sweep, out double ax, out double ay))
                    {
                        return result;
                    }
                    double ex = ox + ax, ey = oy + ay;
                    result.AddRange(ArcToCubics(cx, cy, rx, ry, rotation, large, sweep, ex, ey));
                    cx = ex;
                    cy = ey;
                    break;
                }
                case 'Z':
                    result.Add(new UixPathCommand(UixPathOp.Close, sx, sy));
                    cx = sx;
                    cy = sy;
                    // Z takes no arguments: a following number would be malformed.
                    last = command;
                    command = ' ';
                    continue;
                default:
                    return result;
            }
            last = command;
        }
        return result;
    }

    private static UixPathCommand QuadToCubic(double x0, double y0, double qx, double qy, double x, double y)
        => new(UixPathOp.CubicTo, x, y,
            x0 + 2d / 3d * (qx - x0), y0 + 2d / 3d * (qy - y0),
            x + 2d / 3d * (qx - x), y + 2d / 3d * (qy - y));

    /// <summary>
    /// Converts an SVG elliptical arc from (x0, y0) to (x, y) into cubic Bezier segments of at most
    /// 90 degrees each (SVG spec F.6.5 / F.6.6: radii are scaled up when too small). A zero radius
    /// gives a straight line; identical end points give nothing.
    /// </summary>
    public static IReadOnlyList<UixPathCommand> ArcToCubics(
        double x0, double y0, double rx, double ry, double rotationDegrees, bool largeArc, bool sweep, double x, double y)
    {
        var result = new List<UixPathCommand>();
        if (x0 == x && y0 == y)
        {
            return result;
        }
        rx = Math.Abs(rx);
        ry = Math.Abs(ry);
        if (rx == 0 || ry == 0)
        {
            result.Add(new UixPathCommand(UixPathOp.LineTo, x, y));
            return result;
        }
        double phi = rotationDegrees * Math.PI / 180d;
        double cosPhi = Math.Cos(phi), sinPhi = Math.Sin(phi);
        double dx = (x0 - x) / 2d, dy = (y0 - y) / 2d;
        double x1p = cosPhi * dx + sinPhi * dy;
        double y1p = -sinPhi * dx + cosPhi * dy;
        double lambda = x1p * x1p / (rx * rx) + y1p * y1p / (ry * ry);
        if (lambda > 1)
        {
            double s = Math.Sqrt(lambda);
            rx *= s;
            ry *= s;
        }
        double num = rx * rx * ry * ry - rx * rx * y1p * y1p - ry * ry * x1p * x1p;
        double den = rx * rx * y1p * y1p + ry * ry * x1p * x1p;
        double coef = den == 0 ? 0 : Math.Sqrt(Math.Max(0, num / den));
        if (largeArc == sweep)
        {
            coef = -coef;
        }
        double cxp = coef * rx * y1p / ry;
        double cyp = -coef * ry * x1p / rx;
        double cx = cosPhi * cxp - sinPhi * cyp + (x0 + x) / 2d;
        double cy = sinPhi * cxp + cosPhi * cyp + (y0 + y) / 2d;

        double theta1 = Angle(1, 0, (x1p - cxp) / rx, (y1p - cyp) / ry);
        double delta = Angle((x1p - cxp) / rx, (y1p - cyp) / ry, (-x1p - cxp) / rx, (-y1p - cyp) / ry);
        if (!sweep && delta > 0)
        {
            delta -= 2 * Math.PI;
        }
        else if (sweep && delta < 0)
        {
            delta += 2 * Math.PI;
        }

        int segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2d) - 1e-9));
        double step = delta / segments;
        double k = 4d / 3d * Math.Tan(step / 4d);
        double t = theta1;
        for (int i = 0; i < segments; i++)
        {
            double c1 = Math.Cos(t), s1 = Math.Sin(t);
            double c2 = Math.Cos(t + step), s2 = Math.Sin(t + step);
            // Unit-circle control points, then scale, rotate and translate.
            (double ax1, double ay1) = Map(c1 - k * s1, s1 + k * c1);
            (double ax2, double ay2) = Map(c2 + k * s2, s2 - k * c2);
            (double ex, double ey) = i == segments - 1 ? (x, y) : Map(c2, s2);
            result.Add(new UixPathCommand(UixPathOp.CubicTo, ex, ey, ax1, ay1, ax2, ay2));
            t += step;
        }
        return result;

        (double, double) Map(double ux, double uy)
        {
            double px = ux * rx, py = uy * ry;
            return (cosPhi * px - sinPhi * py + cx, sinPhi * px + cosPhi * py + cy);
        }
    }

    private static double Angle(double ux, double uy, double vx, double vy)
        => Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);

    /// <summary>Tokenizer over SVG path data (numbers like "1.5.5" or "6-6" split as in browsers).</summary>
    private sealed class Reader
    {
        private readonly string s;
        private int pos;

        public Reader(string s) => this.s = s;

        public bool AtEnd => pos >= s.Length;

        public void Advance() => pos++;

        public void SkipSeparators()
        {
            while (pos < s.Length && (char.IsWhiteSpace(s[pos]) || s[pos] == ','))
            {
                pos++;
            }
        }

        public bool PeekCommand(out char c)
        {
            c = pos < s.Length ? s[pos] : ' ';
            return "MmLlHhVvCcSsQqTtAaZz".IndexOf(c) >= 0;
        }

        public bool TryNumbers(int count, out double[] numbers)
        {
            numbers = new double[count];
            for (int i = 0; i < count; i++)
            {
                if (!TryNumber(out numbers[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public bool TryArc(out double rx, out double ry, out double rotation, out bool large, out bool sweep, out double x, out double y)
        {
            large = sweep = false;
            x = y = rotation = ry = 0;
            if (!TryNumber(out rx) || !TryNumber(out ry) || !TryNumber(out rotation) || !TryFlag(out large) || !TryFlag(out sweep))
            {
                return false;
            }
            return TryNumber(out x) && TryNumber(out y);
        }

        private bool TryFlag(out bool flag)
        {
            SkipSeparators();
            flag = false;
            if (pos >= s.Length || (s[pos] != '0' && s[pos] != '1'))
            {
                return false;
            }
            flag = s[pos] == '1';
            pos++;
            return true;
        }

        private bool TryNumber(out double value)
        {
            SkipSeparators();
            value = 0;
            int start = pos;
            if (pos < s.Length && (s[pos] == '-' || s[pos] == '+'))
            {
                pos++;
            }
            bool digits = false;
            bool dot = false;
            while (pos < s.Length)
            {
                char c = s[pos];
                if (char.IsDigit(c))
                {
                    digits = true;
                    pos++;
                }
                else if (c == '.' && !dot)
                {
                    dot = true;
                    pos++;
                }
                else
                {
                    break;
                }
            }
            if (digits && pos < s.Length && (s[pos] == 'e' || s[pos] == 'E'))
            {
                int mark = pos;
                pos++;
                if (pos < s.Length && (s[pos] == '-' || s[pos] == '+'))
                {
                    pos++;
                }
                if (pos < s.Length && char.IsDigit(s[pos]))
                {
                    while (pos < s.Length && char.IsDigit(s[pos]))
                    {
                        pos++;
                    }
                }
                else
                {
                    pos = mark;
                }
            }
            if (!digits)
            {
                pos = start;
                return false;
            }
            return double.TryParse(s.AsSpan(start, pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
