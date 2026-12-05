using System;
using System.Collections.Generic;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixWaypointFormsTests
{
    private static readonly string[] Icons = { "circle", "home", "star", "pick" };

    // Alpha set like vanilla's waypoint colour ints; hex = low 24 bits.
    private static readonly int[] Colors =
    {
        unchecked((int)0xFFFF0000), // #FF0000
        unchecked((int)0xFF00FF00), // #00FF00
        unchecked((int)0xFF0000FF), // #0000FF
        unchecked((int)0xFFFFFFFF), // #FFFFFF
    };

    /// <summary>
    /// Stands in for vanilla's GuiElementTextInput: SetText (= SetValue) always raises the change callback
    /// synchronously; Type simulates a user edit (also raises it).
    /// </summary>
    private sealed class FakeField : IUixWaypointNameField
    {
        private readonly UixWaypointAddForm form;

        public FakeField(UixWaypointAddForm form) => this.form = form;

        public string Text { get; private set; } = "";

        public bool SaveEnabled { get; set; }

        public List<string> SetTextCalls { get; } = new();

        public void SetText(string text)
        {
            SetTextCalls.Add(text);
            Text = text;
            form.OnNameChanged(this, text);
        }

        public void Type(string text)
        {
            Text = text;
            form.OnNameChanged(this, text);
        }
    }

    private static (UixWaypointAddForm Form, FakeField Field) NewAdd(
        Dictionary<string, string>? translations = null,
        Dictionary<string, string>? saved = null)
    {
        var form = new UixWaypointAddForm(Icons, Colors);
        if (translations is not null)
        {
            form.Translate = key => translations.TryGetValue(key, out string? v) ? v : null;
        }
        if (saved is not null)
        {
            form.SavedNameLookup = (icon, color) => saved.TryGetValue(icon + "-" + color, out string? v) ? v : null;
        }
        return (form, new FakeField(form));
    }

    // ---------- Add form: construction ----------

    [Fact]
    public void Add_InitialState()
    {
        var (form, _) = NewAdd();
        Assert.Equal(Icons, form.Icons);
        Assert.Equal(Colors, form.Colors);
        Assert.Equal("circle", form.SelectedIcon);
        Assert.Equal("#FF0000", form.SelectedColor);
        Assert.Equal(0, form.SelectedIconIndex);
        Assert.Equal(0, form.SelectedColorIndex);
        Assert.True(form.AutoSuggest);
        Assert.True(form.AutoSuggestSavedNames);
        Assert.False(form.CurrentNameWasSuggested);
        Assert.Equal(0, form.LastSuggestedNameLength);
        Assert.Null(form.SavedNameLookup);
        Assert.Null(form.Translate);
        Assert.Equal("circle-#FF0000", form.SavedNameKey);
    }

    [Fact]
    public void Add_Ctor_NullOrEmptyLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new UixWaypointAddForm(null!, Colors));
        Assert.Throws<ArgumentNullException>(() => new UixWaypointAddForm(Icons, null!));
        Assert.Equal("icons", Assert.Throws<ArgumentException>(() => new UixWaypointAddForm(Array.Empty<string>(), Colors)).ParamName);
        Assert.Equal("colors", Assert.Throws<ArgumentException>(() => new UixWaypointAddForm(Icons, Array.Empty<int>())).ParamName);
    }

    [Fact]
    public void Add_Ctor_CopiesLists()
    {
        var icons = new List<string> { "a", "b" };
        var colors = new List<int> { 0x112233 };
        var form = new UixWaypointAddForm(icons, colors);
        icons[0] = "z";
        colors[0] = 0;
        Assert.Equal("a", form.Icons[0]);
        Assert.Equal(0x112233, form.Colors[0]);
        Assert.Equal("#112233", form.SelectedColor);
    }

    [Fact]
    public void Add_NullFieldThrows()
    {
        var (form, _) = NewAdd();
        Assert.Throws<ArgumentNullException>(() => form.OnIconSelected(null!, 0));
        Assert.Throws<ArgumentNullException>(() => form.OnColorSelected(null!, 0));
        Assert.Throws<ArgumentNullException>(() => form.AutoSuggestName(null!));
        Assert.Throws<ArgumentNullException>(() => form.OnNameChanged(null!, "x"));
    }

    // ---------- Add form: selection ----------

    [Fact]
    public void Add_Select_UpdatesIconColorAndKey()
    {
        var (form, field) = NewAdd();
        form.OnIconSelected(field, 2);
        form.OnColorSelected(field, 1);
        Assert.Equal("star", form.SelectedIcon);
        Assert.Equal(2, form.SelectedIconIndex);
        Assert.Equal("#00FF00", form.SelectedColor);
        Assert.Equal(1, form.SelectedColorIndex);
        Assert.Equal("star-#00FF00", form.SavedNameKey);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void Add_Select_OutOfRange_FallsBackToFirst(int index)
    {
        var (form, field) = NewAdd();
        form.OnIconSelected(field, 2);
        form.OnColorSelected(field, 2);

        form.OnIconSelected(field, index);
        form.OnColorSelected(field, index);

        Assert.Equal("circle", form.SelectedIcon);
        Assert.Equal(0, form.SelectedIconIndex);
        Assert.Equal("#FF0000", form.SelectedColor);
        Assert.Equal(0, form.SelectedColorIndex);
    }

    // ---------- Add form: auto-suggest ----------

    [Fact]
    public void Add_IconOnlyTranslation_Suggested()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-home"] = "Home" });
        form.OnIconSelected(field, 1);

        Assert.Equal("Home", field.Text);
        Assert.True(field.SaveEnabled);
        Assert.True(form.AutoSuggest);
        Assert.True(form.CurrentNameWasSuggested);
        Assert.Equal(4, form.LastSuggestedNameLength);
    }

    [Fact]
    public void Add_IconColorTranslation_WinsOverIconOnly()
    {
        var (form, field) = NewAdd(new()
        {
            ["wpSuggestion-home"] = "Home",
            ["wpSuggestion-home-#00FF00"] = "Green home",
        });
        form.OnColorSelected(field, 1);
        form.OnIconSelected(field, 1);
        Assert.Equal("Green home", field.Text);
        Assert.Equal(10, form.LastSuggestedNameLength);

        form.OnColorSelected(field, 2);
        Assert.Equal("Home", field.Text);
        Assert.Equal(4, form.LastSuggestedNameLength);
    }

    [Fact]
    public void Add_Translate_GetsVanillaKeys_InOrder()
    {
        var keys = new List<string>();
        var form = new UixWaypointAddForm(Icons, Colors) { Translate = k => { keys.Add(k); return null; } };
        var field = new FakeField(form);
        form.OnIconSelected(field, 1);
        Assert.Equal(new[] { "wpSuggestion-home-#FF0000", "wpSuggestion-home" }, keys);
    }

    [Fact]
    public void Add_SavedName_WinsOverTranslations()
    {
        var (form, field) = NewAdd(
            new() { ["wpSuggestion-home"] = "Home", ["wpSuggestion-home-#FF0000"] = "Red home" },
            new() { ["home-#FF0000"] = "My red house" });
        form.OnIconSelected(field, 1);

        Assert.Equal("My red house", field.Text);
        Assert.Equal(12, form.LastSuggestedNameLength);
        Assert.True(form.CurrentNameWasSuggested);
        Assert.True(field.SaveEnabled);
    }

    [Fact]
    public void Add_SavedNameLookup_ReceivesSelectedIconAndHex()
    {
        var calls = new List<(string, string)>();
        var form = new UixWaypointAddForm(Icons, Colors) { SavedNameLookup = (i, c) => { calls.Add((i, c)); return null; } };
        var field = new FakeField(form);
        form.OnColorSelected(field, 3);
        Assert.Equal(("circle", "#FFFFFF"), Assert.Single(calls));
    }

    [Fact]
    public void Add_SavedName_IgnoredWhenSuggestSavedOff()
    {
        var (form, field) = NewAdd(
            new() { ["wpSuggestion-home"] = "Home" },
            new() { ["home-#FF0000"] = "My red house" });
        form.OnAutoSuggestToggled(false);
        Assert.False(form.AutoSuggestSavedNames);

        form.OnIconSelected(field, 1);
        Assert.Equal("Home", field.Text);
    }

    [Fact]
    public void Add_AutoSuggestToggled_OnlyStoresFlag()
    {
        var (form, field) = NewAdd(saved: new() { ["circle-#FF0000"] = "Saved" });
        form.OnAutoSuggestToggled(false);
        form.OnAutoSuggestToggled(true);
        Assert.True(form.AutoSuggestSavedNames);
        Assert.Empty(field.SetTextCalls);
        Assert.Equal("", field.Text);
    }

    [Fact]
    public void Add_NoSuggestion_ClearsNameAndDisablesSave()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-home"] = "Home" });
        form.OnIconSelected(field, 1);
        Assert.Equal("Home", field.Text);

        form.OnIconSelected(field, 2);
        Assert.Equal("", field.Text);
        Assert.False(field.SaveEnabled);
        Assert.True(form.AutoSuggest);
        Assert.Equal(0, form.LastSuggestedNameLength);
        Assert.True(form.CurrentNameWasSuggested);
    }

    [Fact]
    public void Add_NoTranslator_SuggestsEmpty()
    {
        var (form, field) = NewAdd();
        field.SaveEnabled = true;
        form.OnIconSelected(field, 1);
        Assert.Equal(new[] { "" }, field.SetTextCalls);
        Assert.False(field.SaveEnabled);
    }

    [Fact]
    public void Add_SuggestionSwitch_DifferentLengths_NotCleared()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-home"] = "Home", ["wpSuggestion-star"] = "Shiny star" });
        form.OnIconSelected(field, 1);
        form.OnIconSelected(field, 2);
        Assert.Equal("Shiny star", field.Text);
        Assert.Equal(new[] { "Home", "Shiny star" }, field.SetTextCalls);
        Assert.True(form.AutoSuggest);
    }

    // ---------- Add form: user edits ----------

    [Fact]
    public void Add_TypingNonEmpty_DisablesAutoSuggest_LaterSelectionsKeepName()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-home"] = "Home" }, new() { ["star-#0000FF"] = "Saved" });
        field.Type("My mine");
        Assert.True(field.SaveEnabled);
        Assert.False(form.AutoSuggest);
        Assert.False(form.CurrentNameWasSuggested);

        form.OnIconSelected(field, 1);
        form.OnIconSelected(field, 2);
        form.OnColorSelected(field, 2);
        Assert.Equal("My mine", field.Text);
        Assert.Empty(field.SetTextCalls);
        Assert.Equal("star", form.SelectedIcon);
        Assert.Equal("#0000FF", form.SelectedColor);
    }

    [Fact]
    public void Add_TypingWhitespaceOnly_SaveDisabled_ButAutoSuggestOff()
    {
        var (form, field) = NewAdd();
        field.Type("   ");
        Assert.False(field.SaveEnabled);
        Assert.False(form.AutoSuggest);
    }

    [Fact]
    public void Add_ClearingName_ReEnablesAutoSuggest()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-home"] = "Home" });
        field.Type("x");
        Assert.False(form.AutoSuggest);

        field.Type("");
        Assert.True(form.AutoSuggest);
        Assert.False(field.SaveEnabled);

        form.OnIconSelected(field, 1);
        Assert.Equal("Home", field.Text);
        Assert.True(field.SaveEnabled);
    }

    [Fact]
    public void Add_TypingOverSuggestion_LengthChange_ClearsField_SaveStaysEnabled_VanillaQuirk()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-home"] = "Home" });
        form.OnIconSelected(field, 1);

        field.Type("Homes");

        Assert.Equal("", field.Text);
        Assert.Equal(new[] { "Home", "" }, field.SetTextCalls);
        Assert.True(field.SaveEnabled); // computed from "Homes"; the re-entrant clear is ignored (vanilla)
        Assert.False(form.AutoSuggest); // vanilla: autoSuggest = "Homes".Length == 0
        Assert.False(form.CurrentNameWasSuggested);
        Assert.Equal(0, form.LastSuggestedNameLength);

        // The ignore flag is consumed: the next edit is handled normally and no longer cleared.
        field.Type("a");
        Assert.Equal("a", field.Text);
        Assert.True(field.SaveEnabled);
        Assert.Equal(2, field.SetTextCalls.Count);
    }

    [Fact]
    public void Add_TypingOverSuggestion_SameLength_KeepsText()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-home"] = "Home" });
        form.OnIconSelected(field, 1);

        field.Type("Homx");
        Assert.Equal("Homx", field.Text);
        Assert.False(form.AutoSuggest);
        Assert.Equal(4, form.LastSuggestedNameLength);

        field.Type("Homxy");
        Assert.Equal("", field.Text);
        Assert.Equal(0, form.LastSuggestedNameLength);
    }

    [Fact]
    public void Add_OnNameChanged_NullTreatedAsEmpty()
    {
        var (form, field) = NewAdd();
        field.SaveEnabled = true;
        form.OnNameChanged(field, null);
        Assert.False(field.SaveEnabled);
        Assert.True(form.AutoSuggest);
    }

    [Fact]
    public void Add_AutoSuggestName_NoOpWhenAutoSuggestOff()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-circle"] = "Circle" });
        field.Type("mine");
        form.AutoSuggestName(field);
        Assert.Empty(field.SetTextCalls);
        Assert.Equal("mine", field.Text);
    }

    [Fact]
    public void Add_AutoSuggestName_Direct_SuggestsForCurrentSelection()
    {
        var (form, field) = NewAdd(new() { ["wpSuggestion-circle"] = "Circle" });
        form.AutoSuggestName(field);
        Assert.Equal("Circle", field.Text);
        Assert.Equal(6, form.LastSuggestedNameLength);
    }

    // ---------- Add form: tooltip / saved names / command ----------

    [Fact]
    public void Add_TryGetSavedName_UsesLookup()
    {
        var (form, _) = NewAdd(saved: new() { ["home-#00FF00"] = "Green" });
        Assert.Equal("Green", form.TryGetSavedName("home", "#00FF00"));
        Assert.Null(form.TryGetSavedName("home", "#FF0000"));
        Assert.Null(NewAdd().Form.TryGetSavedName("home", "#00FF00"));
    }

    [Fact]
    public void Add_ColorTooltip_SavedNameForCurrentIconAndThatColour()
    {
        var (form, field) = NewAdd(saved: new() { ["home-#00FF00"] = "Green home", ["circle-#00FF00"] = "Green circle" });
        Assert.Equal("Green circle", form.ColorTooltip(1));
        Assert.Null(form.ColorTooltip(0));

        form.OnIconSelected(field, 1);
        Assert.Equal("Green home", form.ColorTooltip(1));
    }

    [Fact]
    public void Add_ColorTooltip_NullWhenSuggestSavedOff_OrOutOfRange_OrNoLookup()
    {
        var (form, _) = NewAdd(saved: new() { ["circle-#00FF00"] = "Green circle" });
        Assert.Null(form.ColorTooltip(-1));
        Assert.Null(form.ColorTooltip(4));
        form.OnAutoSuggestToggled(false);
        Assert.Null(form.ColorTooltip(1));
        form.OnAutoSuggestToggled(true);
        Assert.Equal("Green circle", form.ColorTooltip(1));

        Assert.Null(NewAdd().Form.ColorTooltip(1));
    }

    [Fact]
    public void Add_SaveCommand_UsesSelection()
    {
        var (form, field) = NewAdd();
        form.OnIconSelected(field, 1);
        form.OnColorSelected(field, 3);
        Assert.Equal("/waypoint addati home =512000.5 =110 =-3.25 True #FFFFFF My base",
            form.SaveCommand("My base", true, 512000.5, 110, -3.25));
        Assert.Equal(UixWaypointCommands.Add("home", 1, 2, 3, false, "#FFFFFF", " x "), form.SaveCommand(" x ", false, 1, 2, 3));
    }

    [Fact]
    public void Add_SaveCommand_Initial_UsesFirstIconAndColour()
    {
        var (form, _) = NewAdd();
        Assert.Equal("/waypoint addati circle =0 =0 =0 False #FF0000 n", form.SaveCommand("n", false, 0, 0, 0));
    }

    // ---------- Edit form ----------

    [Fact]
    public void Edit_KnownIconAndColour()
    {
        var form = new UixWaypointEditForm(Icons, Colors, "star", Colors[2]);
        Assert.Equal(2, form.IconIndex);
        Assert.Equal(2, form.ColorIndex);
        Assert.Equal("star", form.Icon);
        Assert.Equal(Colors[2], form.Color);
        Assert.Equal(Colors, form.Colors);
        Assert.Equal(Icons, form.Icons);
    }

    [Fact]
    public void Edit_UnknownIcon_IndexZero_IconKept()
    {
        var form = new UixWaypointEditForm(Icons, Colors, "modded-icon", Colors[0]);
        Assert.Equal(0, form.IconIndex);
        Assert.Equal("modded-icon", form.Icon);
        Assert.Equal("/waypoint modify 4 #FF0000 modded-icon False t", form.SaveCommand(4, false, "t"));
    }

    [Fact]
    public void Edit_NullIcon_IndexZero()
    {
        var form = new UixWaypointEditForm(Icons, Colors, null, Colors[0]);
        Assert.Equal(0, form.IconIndex);
        Assert.Null(form.Icon);
    }

    [Fact]
    public void Edit_MissingColour_AppendedOnce_SelectedLast_SourceUntouched()
    {
        int custom = unchecked((int)0xFF123456);
        var source = new List<int>(Colors);
        var form = new UixWaypointEditForm(Icons, source, "home", custom);
        Assert.Equal(5, form.Colors.Count);
        Assert.Equal(custom, form.Colors[4]);
        Assert.Equal(4, form.ColorIndex);
        Assert.Equal(4, source.Count);
        Assert.Equal("/waypoint modify 0 #123456 home True n", form.SaveCommand(0, true, "n"));
    }

    [Fact]
    public void Edit_ColourMatch_IsExactIncludingAlpha_LikeVanilla()
    {
        // Same RGB as Colors[0] but different alpha: vanilla's IndexOf does not match it, so it is appended.
        int sameRgbOtherAlpha = 0x00FF0000;
        var form = new UixWaypointEditForm(Icons, Colors, "circle", sameRgbOtherAlpha);
        Assert.Equal(5, form.Colors.Count);
        Assert.Equal(4, form.ColorIndex);
    }

    [Fact]
    public void Edit_Select_UpdatesIconAndColour()
    {
        var form = new UixWaypointEditForm(Icons, Colors, "modded-icon", 0x00ABCDEF);
        form.SelectIcon(3);
        form.SelectColor(1);
        Assert.Equal(3, form.IconIndex);
        Assert.Equal("pick", form.Icon);
        Assert.Equal(1, form.ColorIndex);
        Assert.Equal(Colors[1], form.Color);
        Assert.Equal("/waypoint modify 9 #00FF00 pick True  spaced ", form.SaveCommand(9, true, " spaced "));

        form.SelectColor(4); // the appended custom colour stays selectable
        Assert.Equal(0x00ABCDEF, form.Color);
        Assert.Equal("/waypoint modify 9 #ABCDEF pick False x", form.SaveCommand(9, false, "x"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    [InlineData(100)]
    public void Edit_SelectIcon_OutOfRange_Throws(int index)
    {
        var form = new UixWaypointEditForm(Icons, Colors, "home", Colors[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => form.SelectIcon(index));
        Assert.Equal("home", form.Icon);
        Assert.Equal(1, form.IconIndex);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Edit_SelectColor_OutOfRange_Throws(int index)
    {
        var form = new UixWaypointEditForm(Icons, Colors, "home", Colors[1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => form.SelectColor(index));
        Assert.Equal(Colors[1], form.Color);
        Assert.Equal(1, form.ColorIndex);
    }

    [Fact]
    public void Edit_SelectColor_OnAppendedList_UpperBoundIsNewCount()
    {
        var form = new UixWaypointEditForm(Icons, Colors, "home", 0x00000001);
        form.SelectColor(4);
        Assert.Throws<ArgumentOutOfRangeException>(() => form.SelectColor(5));
    }

    [Fact]
    public void Edit_NullListsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => new UixWaypointEditForm(null!, Colors, "home", 0));
        Assert.Throws<ArgumentNullException>(() => new UixWaypointEditForm(Icons, null!, "home", 0));
    }

    [Fact]
    public void Edit_SaveCommand_MatchesVanillaModify()
    {
        var form = new UixWaypointEditForm(Icons, Colors, "home", Colors[3]);
        Assert.Equal("/waypoint modify 3 #FFFFFF home False Base", form.SaveCommand(3, false, "Base"));
        Assert.Equal(UixWaypointCommands.Modify(3, Colors[3], "home", false, "Base"), form.SaveCommand(3, false, "Base"));
    }

    [Fact]
    public void Edit_DeleteCommand()
    {
        Assert.Equal("/waypoint remove 7", UixWaypointEditForm.DeleteCommand(7));
        Assert.Equal("/waypoint remove 0", UixWaypointEditForm.DeleteCommand(0));
    }
}
