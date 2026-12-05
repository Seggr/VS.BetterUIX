using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// A colour value of a style document (<c>UixVisualJson</c>), resolved against a theme's colour tokens so a style
/// follows the active preset. Grammar (case-insensitive names, whitespace ignored):
/// <code>
/// expr := '#' hex                      -- #RGB, #RGBA, #RRGGBB or #RRGGBBAA (the '#' is required)
///       | 'transparent'
///       | token                        -- a UixColorTokens key in kebab case: primary, on-primary, surface-raised ...
///       | 'lighten(' expr ',' n ')'    -- UixColor.Lighten
///       | 'darken(' expr ',' n ')'     -- UixColor.Darken
///       | 'alpha(' expr ',' n ')'      -- UixColor.WithAlpha (absolute alpha)
///       | 'multiply-alpha(' expr ',' n ')' -- UixColor.MultiplyAlpha
///       | 'mix(' expr ',' expr ',' n ')'   -- UixColor.Mix (RGB towards the second colour, alpha of the first)
/// </code>
/// No colour maths of its own: every function is the matching <see cref="UixColor"/> method. Mirrored by
/// <c>playground/js/style-export.js</c> (<c>STYLE_COLOR_FUNCTIONS</c>, <c>evalColorExpression</c>).
/// Equality and <see cref="ToString"/> use the canonical text (lowercase hex, kebab names, <c>", "</c> separators,
/// numbers as plain decimals via <see cref="UixNumberText.Format"/>).
/// </summary>
public sealed class UixColorExpression : IEquatable<UixColorExpression>
{
    public const string TransparentKeyword = "transparent";

    /// <summary>Function name -> argument count (the last argument is always a number).</summary>
    public static IReadOnlyDictionary<string, int> FunctionArity { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        ["lighten"] = 2,
        ["darken"] = 2,
        ["alpha"] = 2,
        ["multiply-alpha"] = 2,
        ["mix"] = 3,
    };

    private static readonly (Dictionary<string, Func<UixColorTokens, UixColor>> Table, string[] Names) TokenTable = BuildTokenTable();

    private static Dictionary<string, Func<UixColorTokens, UixColor>> Tokens => TokenTable.Table;

    /// <summary>The colour token names (kebab case, <see cref="UixColorTokens"/> declaration order, as in the theme JSON).</summary>
    public static IReadOnlyList<string> TokenNames => TokenTable.Names;

    private readonly Func<UixColorTokens, UixColor> evaluate;

    private UixColorExpression(string text, Func<UixColorTokens, UixColor> evaluate, bool isLiteral)
    {
        Text = text;
        this.evaluate = evaluate;
        IsLiteral = isLiteral;
    }

    /// <summary>Canonical text of the expression.</summary>
    public string Text { get; }

    /// <summary>True for a plain hex colour or <c>transparent</c> (independent of the theme).</summary>
    public bool IsLiteral { get; }

    /// <summary>A literal colour (written as its <see cref="UixColor.ToHex"/>).</summary>
    public static UixColorExpression Literal(UixColor color)
    {
        string hex = color.ToHex();
        UixColor parsed = UixColor.FromHex(hex);
        return new UixColorExpression(hex, _ => parsed, true);
    }

    /// <summary>A bare token reference. Throws <see cref="ArgumentException"/> for an unknown token.</summary>
    public static UixColorExpression Token(string name)
    {
        if (!TryParse(name, out UixColorExpression? expression, out _) || expression is null || expression.IsLiteral
            || !Tokens.ContainsKey(expression.Text))
        {
            throw new ArgumentException($"'{name}' is not a colour token ({string.Join(", ", TokenNames)}).", nameof(name));
        }
        return expression;
    }

    public UixColor Resolve(UixColorTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return evaluate(tokens);
    }

    public UixColor Resolve(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return evaluate(theme.Colors);
    }

    /// <summary>Parses an expression. Throws <see cref="FormatException"/> with the position of the problem.</summary>
    public static UixColorExpression Parse(string text)
    {
        if (!TryParse(text, out UixColorExpression? expression, out string? error))
        {
            throw new FormatException(error);
        }
        return expression!;
    }

    public static bool TryParse(string? text, out UixColorExpression? expression, out string? error)
    {
        expression = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "A colour must not be empty.";
            return false;
        }
        var parser = new Parser(text);
        try
        {
            expression = parser.ParseExpression();
            parser.SkipWhitespace();
            if (!parser.AtEnd)
            {
                throw parser.Error("unexpected text after the colour");
            }
            error = null;
            return true;
        }
        catch (FormatException ex)
        {
            expression = null;
            error = ex.Message;
            return false;
        }
    }

    public override string ToString() => Text;

    public bool Equals(UixColorExpression? other) => other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

    public override bool Equals(object? obj) => Equals(obj as UixColorExpression);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);

    private static (Dictionary<string, Func<UixColorTokens, UixColor>> Table, string[] Names) BuildTokenTable()
    {
        var table = new Dictionary<string, Func<UixColorTokens, UixColor>>(StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        // Reflection keeps the table in sync with UixColorTokens; the names use the theme JSON naming policy.
        foreach (PropertyInfo property in typeof(UixColorTokens).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.PropertyType != typeof(UixColor) || property.GetMethod is null)
            {
                continue;
            }
            string name = JsonNamingPolicy.KebabCaseLower.ConvertName(property.Name);
            MethodInfo getter = property.GetMethod;
            table[name] = tokens => (UixColor)getter.Invoke(tokens, null)!;
            names.Add(name);
        }
        return (table, names.ToArray());
    }

    /// <summary>Plain decimal, shortest round-trip digits, never exponent form (see <see cref="UixNumberText"/>).</summary>
    private static string FormatNumber(float value) => UixNumberText.Format(value);

    /// <summary>Recursive-descent parser over the expression text.</summary>
    private sealed class Parser
    {
        private readonly string source;
        private int pos;

        public Parser(string source)
        {
            this.source = source;
        }

        public bool AtEnd => pos >= source.Length;

        public FormatException Error(string message)
            => new($"Invalid colour '{source}': {message} at position {pos + 1}. Expected #hex, transparent, a colour token "
                + $"or one of {string.Join(", ", FunctionArity.Keys)}(...).");

        public void SkipWhitespace()
        {
            while (!AtEnd && char.IsWhiteSpace(source[pos]))
            {
                pos++;
            }
        }

        public UixColorExpression ParseExpression()
        {
            SkipWhitespace();
            if (AtEnd)
            {
                throw Error("missing colour");
            }
            if (source[pos] == '#')
            {
                int start = pos;
                pos++;
                while (!AtEnd && Uri.IsHexDigit(source[pos]))
                {
                    pos++;
                }
                string hex = source[start..pos];
                if (!UixColor.TryFromHex(hex, out UixColor color))
                {
                    pos = start;
                    throw Error($"'{hex}' is not a valid hex colour");
                }
                return Literal(color);
            }

            int nameStart = pos;
            string name = ReadName();
            if (name.Length == 0)
            {
                throw Error("expected a colour");
            }
            SkipWhitespace();
            if (!AtEnd && source[pos] == '(')
            {
                return ParseFunction(name, nameStart);
            }
            if (string.Equals(name, TransparentKeyword, StringComparison.OrdinalIgnoreCase))
            {
                return new UixColorExpression(TransparentKeyword, _ => UixColor.Transparent, true);
            }
            if (Tokens.TryGetValue(name, out Func<UixColorTokens, UixColor>? token))
            {
                return new UixColorExpression(name.ToLowerInvariant(), token, false);
            }
            pos = nameStart;
            throw Error($"unknown colour token '{name}' (tokens: {string.Join(", ", TokenNames)})");
        }

        private UixColorExpression ParseFunction(string name, int nameStart)
        {
            if (!FunctionArity.TryGetValue(name, out int arity))
            {
                pos = nameStart;
                throw Error($"unknown colour function '{name}'");
            }
            string fn = name.ToLowerInvariant();
            pos++; // (
            var colors = new List<UixColorExpression> { ParseExpression() };
            for (int i = 1; i < arity - 1; i++)
            {
                Expect(',');
                colors.Add(ParseExpression());
            }
            Expect(',');
            float amount = ParseNumber();
            Expect(')');

            UixColorExpression a = colors[0];
            string text = fn + "(" + string.Join(", ", colors) + ", " + FormatNumber(amount) + ")";
            Func<UixColorTokens, UixColor> eval = fn switch
            {
                "lighten" => t => a.evaluate(t).Lighten(amount),
                "darken" => t => a.evaluate(t).Darken(amount),
                "alpha" => t => a.evaluate(t).WithAlpha(amount),
                "multiply-alpha" => t => a.evaluate(t).MultiplyAlpha(amount),
                "mix" => t => a.evaluate(t).Mix(colors[1].evaluate(t), amount),
                _ => throw Error($"unknown colour function '{name}'"),
            };
            bool literal = colors.TrueForAll(c => c.IsLiteral);
            return new UixColorExpression(text, eval, literal);
        }

        private string ReadName()
        {
            int start = pos;
            while (!AtEnd && (char.IsLetterOrDigit(source[pos]) || source[pos] == '-' || source[pos] == '_'))
            {
                pos++;
            }
            return source[start..pos];
        }

        private void Expect(char c)
        {
            SkipWhitespace();
            if (AtEnd || source[pos] != c)
            {
                throw Error($"expected '{c}'");
            }
            pos++;
        }

        private float ParseNumber()
        {
            SkipWhitespace();
            int start = pos;
            while (!AtEnd && (char.IsDigit(source[pos]) || source[pos] is '.' or '-' or '+' or 'e' or 'E'))
            {
                pos++;
            }
            string text = source[start..pos];
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value))
            {
                pos = start;
                throw Error("expected a number");
            }
            return value;
        }
    }
}
