using System;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixFonts.WithOverride"/>: the per-item face hook (select option / menu row <c>LabelFont</c>). Only the argument guard is
/// testable here: every way of obtaining a <see cref="Vintagestory.API.Client.CairoFont"/> instance - its constructors and
/// <c>RuntimeHelpers.GetUninitializedObject</c> alike - runs its type initializer, which creates a native <c>ImageSurface</c> and needs
/// libcairo-2, which the test host does not load (DllNotFoundException, as noted in <see cref="Controls.UixSliderTextsTests"/>). The
/// hook behaviour (null hook keeps the instance, hook gets a clone, null/throwing hook falls back) is therefore not covered by unit tests.
/// </summary>
public sealed class UixFontsWithOverrideTests
{
    [Fact]
    public void NullFont_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixFonts.WithOverride(null!, null));
        Assert.Throws<ArgumentNullException>(() => UixFonts.WithOverride(null!, f => f));
    }
}
