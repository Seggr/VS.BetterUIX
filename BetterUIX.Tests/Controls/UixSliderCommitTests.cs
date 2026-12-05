using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixSlider"/> commit-on-release (<see cref="UixSlider.OnValueCommitted"/>), <see cref="UixSlider.ValueFormatter"/> and
/// <see cref="UixSlider.AlarmValue"/> without rendering. Uses the global GUI scale, hence the global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixSliderCommitTests : IDisposable
{
    private const int Width = 200;

    private readonly ICoreClientAPI capi = FakeClientApi.Create();
    private readonly float savedScale;

    public UixSliderCommitTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private UixSlider NewSlider(float value = 50f, float? upper = null, float valueLabelWidth = 0f)
    {
        ElementBounds bounds = ElementBounds.Fixed(0, 0, Width, 24);
        var slider = new UixSlider(capi, bounds, 0f, 100f, value, 1f, upper, valueLabelWidth: valueLabelWidth);
        bounds.ParentBounds = ElementBounds.Empty;
        bounds.CalcWorldBounds();
        return slider;
    }

    private static MouseEvent Mouse(int x, EnumMouseButton button = EnumMouseButton.Left) => new(x, 12, button, 0);

    // ---------- ValueFormatter / AlarmValue ----------

    [Fact]
    public void ValueFormatter_ReplacesFormat()
    {
        UixSlider slider = NewSlider(value: 100f);
        Assert.Equal("100", slider.ValueText);
        slider.ValueFormatter = v => v >= 100f ? "Unlimited" : v.ToString("0");
        Assert.Equal("Unlimited", slider.ValueText);
        slider.Value = 30f;
        Assert.Equal("30", slider.ValueText);
        slider.ValueFormatter = null;
        slider.Format = "{v} fps";
        Assert.Equal("30 fps", slider.ValueText);
    }

    [Fact]
    public void ValueFormatter_RangeSlider()
    {
        UixSlider slider = NewSlider(value: 10f, upper: 20f);
        slider.ValueFormatter = v => "#" + v;
        Assert.Equal("#10 – #20", slider.ValueText);
    }

    [Fact]
    public void AlarmValue_DefaultNull_Settable()
    {
        UixSlider slider = NewSlider();
        Assert.Null(slider.AlarmValue);
        slider.AlarmValue = 64f;
        Assert.Equal(64f, slider.AlarmValue);
        slider.AlarmValue = null;
        Assert.Null(slider.AlarmValue);
    }

    [Fact]
    public void SettingValue_NeverCommits()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider();
        slider.OnValueCommitted = commits.Add;
        slider.Value = 80f;
        slider.SetValue(0, 20f, notify: true);
        Assert.Empty(commits);
    }

    // ---------- Pointer: commit on release ----------

    [Fact]
    public void Drag_ChangesEveryStep_CommitsOnceOnRelease()
    {
        var changes = new List<float>();
        var commits = new List<float>();
        UixSlider slider = NewSlider();
        slider.OnValueChanged = changes.Add;
        slider.OnValueCommitted = commits.Add;

        slider.OnMouseDownOnElement(capi, Mouse(0));
        Assert.Equal(0f, slider.Value);
        slider.OnMouseMove(capi, Mouse(Width / 2));
        slider.OnMouseMove(capi, Mouse(Width));
        Assert.Equal(100f, slider.Value);
        Assert.Empty(commits);
        Assert.True(changes.Count >= 2);

        slider.OnMouseUp(capi, Mouse(Width));
        Assert.Equal(new[] { 100f }, commits);

        // A later move without a drag neither changes nor commits.
        slider.OnMouseMove(capi, Mouse(0));
        Assert.Equal(100f, slider.Value);
        Assert.Single(commits);
    }

    [Fact]
    public void Drag_BackToStartValue_NoCommit()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider(value: 0f);
        slider.OnValueCommitted = commits.Add;
        slider.OnMouseDownOnElement(capi, Mouse(0));
        slider.OnMouseMove(capi, Mouse(Width));
        slider.OnMouseMove(capi, Mouse(0));
        slider.OnMouseUp(capi, Mouse(0));
        Assert.Empty(commits);
    }

    [Fact]
    public void RightButton_Ignored()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider();
        slider.OnValueCommitted = commits.Add;
        slider.OnMouseDownOnElement(capi, Mouse(0, EnumMouseButton.Right));
        Assert.Equal(50f, slider.Value);
        slider.OnMouseUp(capi, Mouse(0, EnumMouseButton.Right));
        Assert.Empty(commits);
    }

    [Fact]
    public void Disabled_IgnoresPointer()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider();
        slider.Enabled = false;
        slider.OnValueCommitted = commits.Add;
        slider.OnMouseDownOnElement(capi, Mouse(0));
        slider.OnMouseUp(capi, Mouse(0));
        Assert.Equal(50f, slider.Value);
        Assert.Empty(commits);
    }

    [Fact]
    public void RangeSlider_NeverCommits()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider(value: 20f, upper: 80f);
        slider.OnValueCommitted = commits.Add;
        slider.OnMouseDownOnElement(capi, Mouse(0));
        slider.OnMouseUp(capi, Mouse(0));
        Assert.Equal(0f, slider.Value);
        Assert.Empty(commits);
    }

    [Fact]
    public void FocusLostMidDrag_Commits()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider();
        slider.OnValueCommitted = commits.Add;
        slider.OnMouseDownOnElement(capi, Mouse(0));
        slider.OnFocusLost();
        Assert.Equal(new[] { 0f }, commits);
        slider.OnMouseUp(capi, Mouse(0));
        Assert.Single(commits);
    }

    // ---------- Keyboard: commits at once ----------

    [Fact]
    public void KeyboardStep_CommitsImmediately()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider();
        slider.OnValueCommitted = commits.Add;
        slider.OnFocusGained();

        var right = new KeyEvent { KeyCode = (int)GlKeys.Right };
        slider.OnKeyDown(capi, right);
        Assert.True(right.Handled);
        Assert.Equal(51f, slider.Value);
        Assert.Equal(new[] { 51f }, commits);

        slider.OnKeyDown(capi, new KeyEvent { KeyCode = (int)GlKeys.End });
        Assert.Equal(new[] { 51f, 100f }, commits);

        // Already at the maximum: no change, no commit.
        slider.OnKeyDown(capi, new KeyEvent { KeyCode = (int)GlKeys.Right });
        Assert.Equal(2, commits.Count);
    }

    [Fact]
    public void Keyboard_WithoutFocus_Ignored()
    {
        var commits = new List<float>();
        UixSlider slider = NewSlider();
        slider.OnValueCommitted = commits.Add;
        slider.OnKeyDown(capi, new KeyEvent { KeyCode = (int)GlKeys.Right });
        Assert.Equal(50f, slider.Value);
        Assert.Empty(commits);
    }
}
