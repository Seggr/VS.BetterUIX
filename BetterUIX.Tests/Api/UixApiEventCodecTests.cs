using System.Linq;
using BetterUIX.Api;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Datastructures;
using Xunit;

namespace BetterUIX.Tests.Api;

/// <summary>Event bus tree conversion (<see cref="UixApiEventCodec"/>) with hand-built <see cref="TreeAttribute"/>s.</summary>
public class UixApiEventCodecTests
{
    private static TreeAttribute Action(string? text, string? variant = null, string? icon = null, string? evt = null, bool? closes = null)
    {
        var t = new TreeAttribute();
        if (text is not null)
        {
            t.SetString(BetterUixEvents.KeyText, text);
        }
        if (variant is not null)
        {
            t.SetString(BetterUixEvents.KeyVariant, variant);
        }
        if (icon is not null)
        {
            t.SetString(BetterUixEvents.KeyIcon, icon);
        }
        if (evt is not null)
        {
            t.SetString(BetterUixEvents.KeyEvent, evt);
        }
        if (closes is { } c)
        {
            t.SetBool(BetterUixEvents.KeyCloses, c);
        }
        return t;
    }

    private static TreeAttribute ModalWith(params TreeAttribute[] actions)
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyModId, "mymod");
        t.SetString(BetterUixEvents.KeyTitle, "T");
        t[BetterUixEvents.KeyActions] = new TreeArrayAttribute(actions);
        return t;
    }

    // ---------- ReadToast ----------

    [Fact]
    public void ReadToast_Null_Defaults()
    {
        UixApiToastMessage m = UixApiEventCodec.ReadToast(null);
        Assert.Null(m.ModId);
        Assert.Null(m.ClickEvent);
        Assert.Equal(UixFeedbackTone.Info, m.Request.Tone);
        Assert.Equal(UixToastStack.DefaultLifeSeconds, m.Request.LifeSeconds);
    }

    [Fact]
    public void ReadToast_AllFields()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyModId, "MyMod");
        t.SetString(BetterUixEvents.KeyTone, "warn");
        t.SetString(BetterUixEvents.KeyTitle, "Title");
        t.SetString(BetterUixEvents.KeyBody, "Body");
        t.SetString(BetterUixEvents.KeyTitleLangKey, "mymod:t");
        t.SetString(BetterUixEvents.KeyBodyLangKey, "mymod:b");
        t[BetterUixEvents.KeyArgs] = new StringArrayAttribute(new[] { "a", "b" });
        t.SetFloat(BetterUixEvents.KeyLife, 7.5f);
        t.SetString(BetterUixEvents.KeyGroup, "  save ");
        t.SetString(BetterUixEvents.KeyIcon, "check-circle");
        t.SetString(BetterUixEvents.KeyClickEvent, " mymod:clicked ");

        UixApiToastMessage m = UixApiEventCodec.ReadToast(t);

        Assert.Equal("MyMod", m.ModId); // not normalised by the codec
        Assert.Equal("mymod:clicked", m.ClickEvent);
        UixToastRequest r = m.Request;
        Assert.Equal(UixFeedbackTone.Warning, r.Tone);
        Assert.Equal("Title", r.Title);
        Assert.Equal("Body", r.Body);
        Assert.Equal("mymod:t", r.TitleLangKey);
        Assert.Equal("mymod:b", r.BodyLangKey);
        Assert.Equal(new object[] { "a", "b" }, r.Args);
        Assert.Equal(7.5f, r.LifeSeconds);
        Assert.Equal("save", r.Group);
        Assert.Equal(UixIcon.CheckCircle, r.Icon);
    }

    [Fact]
    public void ReadToast_LifeAsInt()
    {
        var t = new TreeAttribute();
        t.SetInt(BetterUixEvents.KeyLife, 12);
        Assert.Equal(12f, UixApiEventCodec.ReadToast(t).Request.LifeSeconds);
    }

    [Fact]
    public void ReadToast_LifeAsDouble()
    {
        var t = new TreeAttribute();
        t.SetDouble(BetterUixEvents.KeyLife, 2.25);
        Assert.Equal(2.25f, UixApiEventCodec.ReadToast(t).Request.LifeSeconds);
    }

    [Fact]
    public void ReadToast_LifeAsLong()
    {
        var t = new TreeAttribute();
        t.SetLong(BetterUixEvents.KeyLife, 9L);
        Assert.Equal(9f, UixApiEventCodec.ReadToast(t).Request.LifeSeconds);
    }

    [Fact]
    public void ReadToast_LifeZero_KeptAsSticky()
    {
        var t = new TreeAttribute();
        t.SetInt(BetterUixEvents.KeyLife, 0);
        Assert.Equal(0f, UixApiEventCodec.ReadToast(t).Request.LifeSeconds);
    }

    [Fact]
    public void ReadToast_LifeAsNumericString_ReadAsNumber()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyLife, "12");
        Assert.Equal(12f, UixApiEventCodec.ReadToast(t).Request.LifeSeconds);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    public void ReadToast_LifeAsGarbageString_DefaultLife(string raw)
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyLife, raw);
        Assert.Equal(UixToastStack.DefaultLifeSeconds, UixApiEventCodec.ReadToast(t).Request.LifeSeconds);
    }

    [Theory]
    [InlineData(" 12 ", 12f)]
    [InlineData("2.5", 2.5f)]
    [InlineData("0", 0f)]
    public void ReadToast_LifeAsNumericString_Parsed(string raw, float expected)
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyLife, raw);
        Assert.Equal(expected, UixApiEventCodec.ReadToast(t).Request.LifeSeconds);
    }

    /// <summary>The life the API applies (ShowToastCore clamps the read value with <see cref="UixApiValidation.ClampLife"/>).</summary>
    [Theory]
    [InlineData("NaN", 5f)]
    [InlineData("Infinity", 60f)]
    [InlineData("-Infinity", 0f)]
    [InlineData(" 12 ", 12f)]
    [InlineData("0.2", 1.5f)]
    [InlineData("abc", 5f)]
    public void ReadToast_LifeString_EffectiveAfterClamp(string raw, float expected)
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyLife, raw);
        Assert.Equal(expected, UixApiValidation.ClampLife(UixApiEventCodec.ReadToast(t).Request.LifeSeconds));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    public void ReadToast_LifeAsGarbageString_NeverThrows(string raw)
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyLife, raw);
        float life = UixApiEventCodec.ReadToast(t).Request.LifeSeconds;
        Assert.False(float.IsNaN(life));
    }

    [Fact]
    public void ReadToast_LifeAsBool_Default()
    {
        var t = new TreeAttribute();
        t.SetBool(BetterUixEvents.KeyLife, true);
        float life = UixApiEventCodec.ReadToast(t).Request.LifeSeconds;
        Assert.True(life == UixToastStack.DefaultLifeSeconds || life == 1f, $"life = {life}");
    }

    [Fact]
    public void ReadToast_UnknownToneAndIcon_Defaults()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyTone, "purple");
        t.SetString(BetterUixEvents.KeyIcon, "unicorn");
        UixToastRequest r = UixApiEventCodec.ReadToast(t).Request;
        Assert.Equal(UixFeedbackTone.Info, r.Tone);
        Assert.Null(r.Icon);
    }

    [Fact]
    public void ReadToast_NumericIcon_Rejected()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyIcon, "3");
        Assert.Null(UixApiEventCodec.ReadToast(t).Request.Icon);
        var u = new TreeAttribute();
        u.SetInt(BetterUixEvents.KeyIcon, 3);
        Assert.Null(UixApiEventCodec.ReadToast(u).Request.Icon);
    }

    [Theory]
    [InlineData("betteruix:toast")]
    [InlineData("BETTERUIX:theme")]
    [InlineData("has space")]
    [InlineData("")]
    public void ReadToast_InvalidClickEvent_Dropped(string evt)
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyClickEvent, evt);
        Assert.Null(UixApiEventCodec.ReadToast(t).ClickEvent);
    }

    [Fact]
    public void ReadToast_SingleStringArg_And16ArgCap()
    {
        var single = new TreeAttribute();
        single.SetString(BetterUixEvents.KeyArgs, "one");
        Assert.Equal(new object[] { "one" }, UixApiEventCodec.ReadToast(single).Request.Args);

        var many = new TreeAttribute();
        many[BetterUixEvents.KeyArgs] = new StringArrayAttribute(Enumerable.Range(0, 20).Select(i => i.ToString()).ToArray());
        Assert.Equal(UixApiValidation.MaxLangArgs, UixApiEventCodec.ReadToast(many).Request.Args!.Length);

        var empty = new TreeAttribute();
        empty[BetterUixEvents.KeyArgs] = new StringArrayAttribute(new string[0]);
        Assert.Null(UixApiEventCodec.ReadToast(empty).Request.Args);
    }

    [Fact]
    public void ReadToast_NumberTitle_ReadAsInvariantString()
    {
        var t = new TreeAttribute();
        t.SetDouble(BetterUixEvents.KeyTitle, 1.5);
        Assert.Equal("1.5", UixApiEventCodec.ReadToast(t).Request.Title);
    }

    [Fact]
    public void ReadToast_BlankGroup_Null()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyGroup, "   ");
        Assert.Null(UixApiEventCodec.ReadToast(t).Request.Group);
    }

    // ---------- ReadDismiss ----------

    [Fact]
    public void ReadDismiss_Null_Defaults()
    {
        Assert.Equal(new UixApiDismissMessage(null, 0, null, false), UixApiEventCodec.ReadDismiss(null));
    }

    [Fact]
    public void ReadDismiss_ById()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyModId, "mymod");
        t.SetInt(BetterUixEvents.KeyId, 42);
        Assert.Equal(new UixApiDismissMessage("mymod", 42, null, false), UixApiEventCodec.ReadDismiss(t));
    }

    [Fact]
    public void ReadDismiss_IdAsLong()
    {
        var t = new TreeAttribute();
        t.SetLong(BetterUixEvents.KeyId, 7L);
        Assert.Equal(7, UixApiEventCodec.ReadDismiss(t).Id);
    }

    [Fact]
    public void ReadDismiss_GroupAndAll()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyGroup, " g ");
        t.SetBool(BetterUixEvents.KeyAll, true);
        UixApiDismissMessage m = UixApiEventCodec.ReadDismiss(t);
        Assert.Equal(0, m.Id);
        Assert.Equal("g", m.Group);
        Assert.True(m.All);
    }

    [Fact]
    public void ReadDismiss_GarbageId_ZeroNoThrow()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyId, "not a number");
        t.SetString(BetterUixEvents.KeyAll, "maybe");
        UixApiDismissMessage m = UixApiEventCodec.ReadDismiss(t);
        Assert.Equal(0, m.Id);
        Assert.False(m.All);
    }

    // ---------- ReadModal ----------

    [Fact]
    public void ReadModal_Null_Empty()
    {
        UixApiModalMessage m = UixApiEventCodec.ReadModal(null);
        Assert.Null(m.ModId);
        Assert.Equal(string.Empty, m.Title);
        Assert.Equal(string.Empty, m.Body);
        Assert.Empty(m.Actions);
        Assert.Null(m.CloseEvent);
    }

    [Fact]
    public void ReadModal_Fields_AndCaps()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyModId, "mymod");
        t.SetString(BetterUixEvents.KeyTitle, new string('t', 200));
        t.SetString(BetterUixEvents.KeyBody, new string('b', 5000));
        t.SetString(BetterUixEvents.KeyTitleLangKey, "mymod:title");
        t.SetString(BetterUixEvents.KeyIcon, "bell");
        t.SetString(BetterUixEvents.KeyCloseEvent, "mymod:closed");
        t[BetterUixEvents.KeyArgs] = new StringArrayAttribute(new[] { "x" });

        UixApiModalMessage m = UixApiEventCodec.ReadModal(t);

        Assert.Equal("mymod", m.ModId);
        Assert.Equal(UixApiValidation.MaxTitleLength, m.Title.Length);
        Assert.EndsWith("…", m.Title);
        Assert.Equal(UixApiValidation.MaxModalBodyLength, m.Body.Length);
        Assert.Equal("mymod:title", m.TitleLangKey);
        Assert.Null(m.BodyLangKey);
        Assert.Equal(new object[] { "x" }, m.Args);
        Assert.Equal(UixIcon.Bell, m.Icon);
        Assert.Equal("mymod:closed", m.CloseEvent);
        Assert.Empty(m.Actions);
    }

    [Fact]
    public void ReadModal_ReservedCloseEvent_Dropped()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyCloseEvent, "betteruix:modal");
        Assert.Null(UixApiEventCodec.ReadModal(t).CloseEvent);
    }

    [Fact]
    public void ReadModal_DefaultVariants_FirstPrimaryRestSecondary()
    {
        UixApiModalMessage m = UixApiEventCodec.ReadModal(ModalWith(Action("A"), Action("B"), Action("C")));
        Assert.Equal(new[] { UixButtonVariant.Primary, UixButtonVariant.Secondary, UixButtonVariant.Secondary },
            m.Actions.Select(a => a.Variant));
    }

    [Fact]
    public void ReadModal_ExplicitVariantsKept_UnknownFallsBackByPosition()
    {
        UixApiModalMessage m = UixApiEventCodec.ReadModal(ModalWith(
            Action("Cancel", variant: "ghost"),
            Action("Weird", variant: "sparkly"),
            Action("Delete", variant: "DANGER")));
        Assert.Equal(new[] { UixButtonVariant.Ghost, UixButtonVariant.Secondary, UixButtonVariant.Danger },
            m.Actions.Select(a => a.Variant));
    }

    [Fact]
    public void ReadModal_CapsAtFourActions()
    {
        TreeAttribute[] six = Enumerable.Range(1, 6).Select(i => Action("A" + i)).ToArray();
        UixApiModalMessage m = UixApiEventCodec.ReadModal(ModalWith(six));
        Assert.Equal(UixApiValidation.MaxModalActions, m.Actions.Count);
        Assert.Equal(new[] { "A1", "A2", "A3", "A4" }, m.Actions.Select(a => a.Text));
    }

    [Fact]
    public void ReadModal_EmptyActionsSkipped_DoNotConsumeCapOrPrimary()
    {
        UixApiModalMessage m = UixApiEventCodec.ReadModal(ModalWith(
            Action(null), Action("   "), Action(""), Action("First"), Action("Second")));
        Assert.Equal(new[] { "First", "Second" }, m.Actions.Select(a => a.Text));
        Assert.Equal(UixButtonVariant.Primary, m.Actions[0].Variant);
        Assert.Equal(UixButtonVariant.Secondary, m.Actions[1].Variant);
    }

    [Fact]
    public void ReadModal_ActionFields()
    {
        UixApiModalMessage m = UixApiEventCodec.ReadModal(ModalWith(
            Action("  Go  ", icon: "check", evt: "mymod:go", closes: false),
            Action(new string('x', 60), evt: "betteruix:modal"),
            Action("Default")));

        UixApiModalActionMessage go = m.Actions[0];
        Assert.Equal("Go", go.Text);
        Assert.Equal(UixIcon.Check, go.Icon);
        Assert.Equal("mymod:go", go.Event);
        Assert.False(go.Closes);

        UixApiModalActionMessage longOne = m.Actions[1];
        Assert.Equal(UixApiValidation.MaxActionTextLength, longOne.Text.Length);
        Assert.Null(longOne.Event); // reserved prefix dropped
        Assert.True(longOne.Closes);

        Assert.True(m.Actions[2].Closes); // closes defaults to true
        Assert.Null(m.Actions[2].Icon);
    }

    [Fact]
    public void ReadModal_ActionsNotAnArray_Ignored()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyActions, "OK");
        Assert.Empty(UixApiEventCodec.ReadModal(t).Actions);
    }

    // ---------- WriteResult ----------

    [Fact]
    public void WriteResult_SetsHandledVersionAndId_RemovesError()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyError, "stale");
        UixApiEventCodec.WriteResult(t, 5, null);
        Assert.True(t.GetBool(BetterUixEvents.KeyHandled));
        Assert.Equal(BetterUixApi.ApiVersion, t.GetInt(BetterUixEvents.KeyApiVersion));
        Assert.Equal(5, t.GetInt(BetterUixEvents.KeyId));
        Assert.False(t.HasAttribute(BetterUixEvents.KeyError));
    }

    [Fact]
    public void WriteResult_ErrorSet_IdOmittedWhenNull()
    {
        var t = new TreeAttribute();
        UixApiEventCodec.WriteResult(t, null, BetterUixEvents.ErrorRateLimited);
        Assert.True(t.GetBool(BetterUixEvents.KeyHandled));
        Assert.Equal("rate-limited", t.GetString(BetterUixEvents.KeyError));
        Assert.False(t.HasAttribute(BetterUixEvents.KeyId));
    }

    [Fact]
    public void WriteResult_NullTree_NoThrow()
    {
        UixApiEventCodec.WriteResult(null, 1, "x");
    }

    // ---------- Title bar reserve ----------

    [Fact]
    public void ReadTitleBarReserve_NullTree_Zero()
    {
        Assert.Equal(new UixApiTitleBarReserveMessage(0f, 0f), UixApiEventCodec.ReadTitleBarReserve(null));
    }

    [Fact]
    public void ReadTitleBarReserve_MissingKeys_Zero()
    {
        Assert.Equal(new UixApiTitleBarReserveMessage(0f, 0f), UixApiEventCodec.ReadTitleBarReserve(new TreeAttribute()));
    }

    [Fact]
    public void ReadTitleBarReserve_Floats()
    {
        var t = new TreeAttribute();
        t.SetFloat(BetterUixEvents.KeyWidth, 412.5f);
        t.SetFloat(BetterUixEvents.KeyHeight, 31f);
        Assert.Equal(new UixApiTitleBarReserveMessage(412.5f, 31f), UixApiEventCodec.ReadTitleBarReserve(t));
    }

    [Fact]
    public void ReadTitleBarReserve_OnlyWidth_HeightZero()
    {
        var t = new TreeAttribute();
        t.SetInt(BetterUixEvents.KeyWidth, 400);
        Assert.Equal(new UixApiTitleBarReserveMessage(400f, 0f), UixApiEventCodec.ReadTitleBarReserve(t));
    }

    [Fact]
    public void ReadTitleBarReserve_IntLongDouble()
    {
        var t = new TreeAttribute();
        t.SetLong(BetterUixEvents.KeyWidth, 640L);
        t.SetDouble(BetterUixEvents.KeyHeight, 26.25);
        Assert.Equal(new UixApiTitleBarReserveMessage(640f, 26.25f), UixApiEventCodec.ReadTitleBarReserve(t));

        var i = new TreeAttribute();
        i.SetInt(BetterUixEvents.KeyWidth, 300);
        i.SetInt(BetterUixEvents.KeyHeight, 28);
        Assert.Equal(new UixApiTitleBarReserveMessage(300f, 28f), UixApiEventCodec.ReadTitleBarReserve(i));
    }

    [Theory]
    [InlineData("400", 400f)]
    [InlineData(" 412.5 ", 412.5f)]
    [InlineData("1e2", 100f)]
    [InlineData("0", 0f)]
    [InlineData("-5", 0f)]
    [InlineData("NaN", 0f)]
    [InlineData("Infinity", 0f)]
    [InlineData("1e300", 0f)]  // overflows float: infinite -> 0
    [InlineData("412,5", 0f)]  // not invariant culture
    [InlineData("wide", 0f)]
    [InlineData("", 0f)]
    [InlineData("   ", 0f)]
    public void ReadTitleBarReserve_StringValues_InvariantCultureOrZero(string text, float expected)
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyWidth, text);
        t.SetString(BetterUixEvents.KeyHeight, text);
        Assert.Equal(new UixApiTitleBarReserveMessage(expected, expected), UixApiEventCodec.ReadTitleBarReserve(t));
    }

    [Fact]
    public void ReadTitleBarReserve_NullStringValue_ZeroNoThrow()
    {
        var t = new TreeAttribute();
        t[BetterUixEvents.KeyWidth] = new StringAttribute(null);
        Assert.Equal(0f, UixApiEventCodec.ReadTitleBarReserve(t).Width);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-400f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ReadTitleBarReserve_NotPositiveOrNotFinite_Zero(float value)
    {
        var t = new TreeAttribute();
        t.SetFloat(BetterUixEvents.KeyWidth, value);
        t.SetDouble(BetterUixEvents.KeyHeight, value);
        Assert.Equal(new UixApiTitleBarReserveMessage(0f, 0f), UixApiEventCodec.ReadTitleBarReserve(t));
    }

    [Fact]
    public void ReadTitleBarReserve_NegativeIntAndLong_Zero()
    {
        var t = new TreeAttribute();
        t.SetInt(BetterUixEvents.KeyWidth, -400);
        t.SetLong(BetterUixEvents.KeyHeight, -31L);
        Assert.Equal(new UixApiTitleBarReserveMessage(0f, 0f), UixApiEventCodec.ReadTitleBarReserve(t));
    }

    [Fact]
    public void ReadTitleBarReserve_DoubleBeyondFloat_Zero()
    {
        var t = new TreeAttribute();
        t.SetDouble(BetterUixEvents.KeyWidth, 1e300);
        Assert.Equal(0f, UixApiEventCodec.ReadTitleBarReserve(t).Width);
    }

    [Fact]
    public void ReadTitleBarReserve_GarbageTypes_ZeroNoThrow()
    {
        var t = new TreeAttribute();
        t.SetBool(BetterUixEvents.KeyWidth, true);
        t[BetterUixEvents.KeyHeight] = new TreeAttribute();
        Assert.Equal(new UixApiTitleBarReserveMessage(0f, 0f), UixApiEventCodec.ReadTitleBarReserve(t));

        var a = new TreeAttribute();
        a[BetterUixEvents.KeyWidth] = new StringArrayAttribute(new[] { "400" });
        a[BetterUixEvents.KeyHeight] = new FloatArrayAttribute(new[] { 31f });
        Assert.Equal(new UixApiTitleBarReserveMessage(0f, 0f), UixApiEventCodec.ReadTitleBarReserve(a));
    }

    [Fact]
    public void WriteTitleBarReserve_SetsHandledVersionReserve_RemovesError()
    {
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyError, BetterUixEvents.ErrorNotReady);
        t.SetFloat(BetterUixEvents.KeyWidth, 400f);
        UixApiEventCodec.WriteTitleBarReserve(t, 118.2f);
        Assert.True(t.GetBool(BetterUixEvents.KeyHandled));
        Assert.Equal(BetterUixApi.ApiVersion, t.GetInt(BetterUixEvents.KeyApiVersion));
        Assert.False(t.HasAttribute(BetterUixEvents.KeyError));
        Assert.False(t.HasAttribute(BetterUixEvents.KeyId));
        Assert.IsType<FloatAttribute>(t[BetterUixEvents.KeyReserve]);
        Assert.Equal(118.2f, t.GetFloat(BetterUixEvents.KeyReserve));
        Assert.Equal(400f, t.GetFloat(BetterUixEvents.KeyWidth)); // request keys left alone
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-3f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void WriteTitleBarReserve_NotPositiveOrNotFinite_WritesZero(float reserve)
    {
        var t = new TreeAttribute();
        UixApiEventCodec.WriteTitleBarReserve(t, reserve);
        Assert.True(t.GetBool(BetterUixEvents.KeyHandled));
        Assert.True(t.HasAttribute(BetterUixEvents.KeyReserve));
        float written = t.GetFloat(BetterUixEvents.KeyReserve, -1f);
        Assert.Equal(0f, written);
        Assert.False(float.IsNegative(written)); // not -0
    }

    [Fact]
    public void WriteTitleBarReserve_OverwritesAnEarlierReserve()
    {
        var t = new TreeAttribute();
        UixApiEventCodec.WriteTitleBarReserve(t, 50f);
        UixApiEventCodec.WriteTitleBarReserve(t, 62.2f);
        Assert.Equal(62.2f, t.GetFloat(BetterUixEvents.KeyReserve));
    }

    [Fact]
    public void WriteTitleBarReserve_NullTree_NoThrow()
    {
        UixApiEventCodec.WriteTitleBarReserve(null, 10f);
    }

    // ---------- Theme ----------

    [Fact]
    public void WriteTheme_NameAndColorKeysMatchColorKeys()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        var t = new TreeAttribute();
        t.SetString(BetterUixEvents.KeyError, "old");
        UixApiEventCodec.WriteTheme(t, theme);

        Assert.True(t.GetBool(BetterUixEvents.KeyHandled));
        Assert.Equal(BetterUixApi.ApiVersion, t.GetInt(BetterUixEvents.KeyApiVersion));
        Assert.False(t.HasAttribute(BetterUixEvents.KeyError));
        Assert.Equal(theme.Name ?? string.Empty, t.GetString(BetterUixEvents.KeyName));
        var colors = Assert.IsAssignableFrom<ITreeAttribute>(t[BetterUixEvents.KeyColors]);
        AssertColorTree(colors, theme);
    }

    [Fact]
    public void WriteTheme_NullTree_NoThrow()
    {
        UixApiEventCodec.WriteTheme(null, UixDefaultTheme.Dark);
    }

    [Fact]
    public void Colors_KeysExactlyColorKeys_ValuesAreHex()
    {
        AssertColorTree(UixApiEventCodec.Colors(UixDefaultTheme.Dark), UixDefaultTheme.Dark);
    }

    [Fact]
    public void Colors_DocumentedFormat_AlwaysEightHexDigits()
    {
        ITreeAttribute colors = UixApiEventCodec.Colors(UixDefaultTheme.Dark);
        foreach (string key in BetterUixEvents.ColorKeys)
        {
            Assert.Matches("^#[0-9a-fA-F]{8}$", colors.GetString(key));
        }
    }

    [Fact]
    public void Colors_OpaqueEndsInFf_TranslucentKeepsAlpha()
    {
        UixTheme dark = UixDefaultTheme.Dark;
        UixTheme t = dark with { Colors = dark.Colors with { Primary = UixColor.FromHex("#112233"), Border = UixColor.FromHex("#AABBCC80") } };
        ITreeAttribute colors = UixApiEventCodec.Colors(t);
        Assert.Equal("#112233ff", colors.GetString("primary"));
        Assert.Equal("#aabbcc80", colors.GetString("border"));
    }

    [Fact]
    public void Colors_FollowTheTheme()
    {
        UixTheme dark = UixDefaultTheme.Dark;
        UixTheme red = dark with { Colors = dark.Colors with { Primary = UixColor.FromHex("#ff0000") } };
        Assert.Equal("#ff0000ff", UixApiEventCodec.Colors(red).GetString("primary"));
    }

    [Fact]
    public void ThemeChangedPayload_VersionNameColors_NoHandled()
    {
        TreeAttribute p = UixApiEventCodec.ThemeChangedPayload(UixDefaultTheme.Dark);
        Assert.Equal(BetterUixApi.ApiVersion, p.GetInt(BetterUixEvents.KeyApiVersion));
        Assert.Equal(UixDefaultTheme.Dark.Name ?? string.Empty, p.GetString(BetterUixEvents.KeyName));
        Assert.False(p.HasAttribute(BetterUixEvents.KeyHandled));
        AssertColorTree(Assert.IsAssignableFrom<ITreeAttribute>(p[BetterUixEvents.KeyColors]), UixDefaultTheme.Dark);
    }

    /// <summary>ToHex padded to #rrggbbaa (ToHex drops the alpha pair when opaque).</summary>
    private static string Hex8(UixColor c)
    {
        string hex = c.ToHex();
        return hex.Length == 7 ? hex + "ff" : hex;
    }

    private static void AssertColorTree(ITreeAttribute colors, UixTheme theme)
    {
        Assert.Equal(BetterUixEvents.ColorKeys.Count, colors.Count);
        foreach (string key in BetterUixEvents.ColorKeys)
        {
            string? hex = colors.GetString(key);
            Assert.False(string.IsNullOrEmpty(hex), key);
            Assert.Matches("^#[0-9a-f]{8}$", hex);
        }
        Assert.Equal(Hex8(theme.Colors.Background), colors.GetString("background"));
        Assert.Equal(Hex8(theme.Colors.Danger), colors.GetString("danger"));
        Assert.Equal(Hex8(theme.Colors.TextMuted), colors.GetString("textMuted"));
    }

    // ---------- Payload builders ----------

    [Fact]
    public void ClickPayload()
    {
        TreeAttribute p = UixApiEventCodec.ClickPayload(3, "mymod");
        Assert.Equal(3, p.GetInt(BetterUixEvents.KeyId));
        Assert.Equal("mymod", p.GetString(BetterUixEvents.KeyModId));
        Assert.Equal(2, p.Count);
        Assert.Equal(string.Empty, UixApiEventCodec.ClickPayload(1, null!).GetString(BetterUixEvents.KeyModId));
    }

    [Fact]
    public void ModalActionPayload()
    {
        TreeAttribute p = UixApiEventCodec.ModalActionPayload(9, "mymod", 2, "Delete");
        Assert.Equal("mymod", p.GetString(BetterUixEvents.KeyModId));
        Assert.Equal(9, p.GetInt(BetterUixEvents.KeyId));
        Assert.Equal(2, p.GetInt(BetterUixEvents.KeyAction));
        Assert.Equal("Delete", p.GetString(BetterUixEvents.KeyText));
        Assert.Equal(4, p.Count);
    }

    [Theory]
    [InlineData(UixModalCloseReason.Escape, "escape")]
    [InlineData(UixModalCloseReason.CloseButton, "closebutton")]
    [InlineData(UixModalCloseReason.Backdrop, "backdrop")]
    [InlineData(UixModalCloseReason.Action, "action")]
    [InlineData(UixModalCloseReason.Programmatic, "programmatic")]
    public void ModalClosePayload_ReasonLowerCase(UixModalCloseReason reason, string expected)
    {
        TreeAttribute p = UixApiEventCodec.ModalClosePayload(4, "mymod", reason);
        Assert.Equal("mymod", p.GetString(BetterUixEvents.KeyModId));
        Assert.Equal(4, p.GetInt(BetterUixEvents.KeyId));
        Assert.Equal(expected, p.GetString(BetterUixEvents.KeyReason));
    }

    // ---------- Constants ----------

    [Fact]
    public void ColorKeys_Distinct_ElevenTokens()
    {
        Assert.Equal(11, BetterUixEvents.ColorKeys.Count);
        Assert.Equal(BetterUixEvents.ColorKeys.Count, BetterUixEvents.ColorKeys.Distinct().Count());
    }

    [Fact]
    public void EventNames_AllInReservedNamespace()
    {
        foreach (string name in new[] { BetterUixEvents.Toast, BetterUixEvents.ToastDismiss, BetterUixEvents.Modal, BetterUixEvents.Theme, BetterUixEvents.ThemeChanged,
                     BetterUixEvents.TitleBarReserve })
        {
            Assert.StartsWith(UixApiValidation.ReservedEventPrefix, name);
            Assert.False(UixApiValidation.IsValidEventName(name)); // a mod can never make BetterUIX push its own events
        }
    }

    [Fact]
    public void TitleBarReserve_NameAndKeys_DocumentedValues()
    {
        Assert.Equal("betteruix:title-bar-reserve", BetterUixEvents.TitleBarReserve);
        Assert.Equal("width", BetterUixEvents.KeyWidth);
        Assert.Equal("height", BetterUixEvents.KeyHeight);
        Assert.Equal("reserve", BetterUixEvents.KeyReserve);
    }

    [Fact]
    public void TitleBarReserve_KeysDistinctFromTheReplyKeys()
    {
        string[] keys = { BetterUixEvents.KeyWidth, BetterUixEvents.KeyHeight, BetterUixEvents.KeyReserve, BetterUixEvents.KeyHandled,
            BetterUixEvents.KeyApiVersion, BetterUixEvents.KeyError, BetterUixEvents.KeyId };
        Assert.Equal(keys.Length, keys.Distinct().Count());
    }
}
