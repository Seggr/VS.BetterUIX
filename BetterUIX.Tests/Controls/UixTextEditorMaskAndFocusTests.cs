using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// Login fixes: <see cref="UixTextEditor"/> password masking (vanilla's <c>HideCharacters()</c>: the caret measures the drawn
/// <see cref="UixTextEditor.VanillaMaskChar"/> mask, the text itself is never changed) and the editors deferring vanilla's focus
/// overlay to their field (<c>FocusRingOwner</c>, wired by <see cref="UixTextFieldBase"/>'s <c>AttachEditor</c>). The real
/// constructors need native cairo (<see cref="CairoFont"/>'s type initializer loads libcairo-2), so the state is set on uninitialised
/// instances, like the number editor / dropdown focus tests in <see cref="UixHitFollowsOffsetTests"/>. Uses a dummy value, never real
/// credentials. Touches <see cref="UixRuntime.Current"/> (none expected), hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixTextEditorMaskAndFocusTests
{
    private const string Dummy = "not-a-secret";

    private sealed class RingProbe : IUixFocusRingOwner
    {
        public bool DrawsOwnFocusRing { get; set; }
    }

    private static T Uninitialised<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    /// <summary>Puts <paramref name="value"/> in vanilla's <c>lines</c> (what <c>GetText()</c> reads) without composing.</summary>
    private static void SetLines(GuiElementEditableTextBase editor, string value)
    {
        FieldInfo? lines = typeof(GuiElementEditableTextBase).GetField("lines", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(lines);
        lines!.SetValue(editor, new List<string> { value });
    }

    /// <summary>A field with its (uninitialised) editor in the private <c>editor</c> field, wired through the real <c>AttachEditor</c>.</summary>
    private static TField Attached<TField, TEditor>(out TEditor editor) where TField : UixTextFieldBase
    {
        var field = Uninitialised<TField>();
        editor = Uninitialised<TEditor>();
        FieldInfo? slot = typeof(TField).GetField("editor", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(slot);
        Assert.Equal(typeof(TEditor), slot!.FieldType);
        slot.SetValue(field, editor);
        MethodInfo? attach = typeof(UixTextFieldBase).GetMethod("AttachEditor", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(attach);
        attach!.Invoke(field, null);
        return field;
    }

    // ---------- Types ----------

    [Fact]
    public void VanillaMaskChar_IsBell()
        => Assert.Equal('\a', UixTextEditor.VanillaMaskChar);

    [Fact]
    public void Editors_AreFocusRingOwners()
    {
        Assert.True(typeof(IUixFocusRingOwner).IsAssignableFrom(typeof(UixTextEditor)));
        Assert.True(typeof(IUixFocusRingOwner).IsAssignableFrom(typeof(UixTextAreaEditor)));
    }

    // ---------- Masking ----------

    [Fact]
    public void IsHidingCharacters_FalseByDefault_TrueAfterHideCharacters()
    {
        var editor = Uninitialised<UixTextEditor>();
        Assert.False(editor.IsHidingCharacters);
        editor.HideCharacters();
        Assert.True(editor.IsHidingCharacters); // the compiled reader found vanilla's hideCharacters flag
    }

    [Fact]
    public void HideCharacters_LeavesGetTextUnchanged()
    {
        var editor = Uninitialised<UixTextEditor>();
        SetLines(editor, Dummy);
        Assert.Equal(Dummy, editor.GetText());
        editor.HideCharacters();
        Assert.True(editor.IsHidingCharacters);
        Assert.Equal(Dummy, editor.GetText()); // masking only changes what is drawn (and where the caret is measured)
    }

    // ---------- Focus ring owner ----------

    [Fact]
    public void TextInput_AttachEditor_FocusRingOwnerIsTheField()
    {
        UixTextInput input = Attached<UixTextInput, UixTextEditor>(out UixTextEditor editor);
        Assert.Same(editor, input.TextEditor);
        Assert.Same(input, editor.FocusRingOwner);
    }

    [Fact]
    public void TextArea_AttachEditor_FocusRingOwnerIsTheField()
    {
        UixTextArea area = Attached<UixTextArea, UixTextAreaEditor>(out UixTextAreaEditor editor);
        Assert.Same(editor, area.Editor);
        Assert.Same(area, editor.FocusRingOwner);
    }

    [Fact]
    public void TextEditor_DrawsOwnFocusRing_DelegatesToTheOwner()
    {
        var editor = Uninitialised<UixTextEditor>();
        Assert.Null(editor.FocusRingOwner);
        Assert.False(editor.DrawsOwnFocusRing); // no owner: vanilla's overlay stays
        var probe = new RingProbe();
        editor.FocusRingOwner = probe;
        Assert.False(editor.DrawsOwnFocusRing);
        probe.DrawsOwnFocusRing = true;
        Assert.True(editor.DrawsOwnFocusRing);
        editor.FocusRingOwner = null;
        Assert.False(editor.DrawsOwnFocusRing);
    }

    [Fact]
    public void TextAreaEditor_DrawsOwnFocusRing_DelegatesToTheOwner()
    {
        var editor = Uninitialised<UixTextAreaEditor>();
        Assert.Null(editor.FocusRingOwner);
        Assert.False(editor.DrawsOwnFocusRing);
        var probe = new RingProbe();
        editor.FocusRingOwner = probe;
        Assert.False(editor.DrawsOwnFocusRing);
        probe.DrawsOwnFocusRing = true;
        Assert.True(editor.DrawsOwnFocusRing);
        editor.FocusRingOwner = null;
        Assert.False(editor.DrawsOwnFocusRing);
    }

    [Fact]
    public void AttachedEditors_NoRuntime_NoRingOfOurs()
    {
        // Without a UixRuntime the field draws no ring, so its editor keeps vanilla's overlay too.
        Assert.Null(UixRuntime.Current);
        UixTextInput input = Attached<UixTextInput, UixTextEditor>(out UixTextEditor editor);
        Assert.False(input.DrawsOwnFocusRing);
        Assert.False(editor.DrawsOwnFocusRing);
        UixTextArea area = Attached<UixTextArea, UixTextAreaEditor>(out UixTextAreaEditor areaEditor);
        Assert.False(area.DrawsOwnFocusRing);
        Assert.False(areaEditor.DrawsOwnFocusRing);
    }
}
