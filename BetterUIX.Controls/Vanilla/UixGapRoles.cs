namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The one shared set of spacing roles (STYLE-GUIDE 7.2 / 7.3, decision D18): the same role uses the same value in every
/// layout, picked by family (compact shell for converted vanilla windows, standard for cards / modals, menu for full-screen
/// menu screens) and never mixed within one window. Layouts reference these instead of redeclaring the literal; a
/// per-layout constant may stay as a named alias of its role (<c>public const float ButtonGap = UixGapRoles.ButtonRow;</c>).
/// All values are unscaled GUI units. The playground mirrors these constants (<c>GAP_ROLES</c> in <c>interfaces.js</c>).
/// </summary>
public static class UixGapRoles
{
    // ---------- Both families ----------

    /// <summary>Scrollbar gutter: content (text well, slot grid, list) to its scrollbar.</summary>
    public const float ScrollbarGutter = 4f;

    /// <summary>Button to button in one row.</summary>
    public const float ButtonRow = 8f;

    /// <summary>Switch / checkbox to its label.</summary>
    public const float SwitchLabel = 8f;

    // ---------- Compact shell (tier C converted windows, DES-0012) ----------

    /// <summary>Section to section in a compact-shell window.</summary>
    public const float CompactSection = 10f;

    /// <summary>Column to column in a compact-shell window.</summary>
    public const float CompactColumn = 10f;

    /// <summary>Content to the footer button row in a compact-shell window.</summary>
    public const float CompactFooter = 10f;

    /// <summary>Title bar to the first content row in a compact-shell window.</summary>
    public const float CompactTitleContent = UixDialogShellLayout.ContentGap;

    // ---------- Standard (cards, modals) / menu ----------

    /// <summary>Section to section in a standard card / modal / menu screen.</summary>
    public const float StandardSection = 16f;

    /// <summary>Column to column in a standard card / modal.</summary>
    public const float StandardColumn = 16f;

    /// <summary>Column to column on a full-screen menu screen.</summary>
    public const float MenuColumn = 24f;

    /// <summary>Content to the footer button row in a standard card / modal / menu screen.</summary>
    public const float StandardFooter = 16f;

    /// <summary>Title to the first content row in a standard card / modal.</summary>
    public const float StandardTitleContent = 12f;

    // ---------- Outer padding families (STYLE-GUIDE 7.2 "dialog outer padding standard") ----------

    /// <summary>Outer padding of a compact-shell window.</summary>
    public const float CompactPadding = UixDialogShellLayout.Padding;

    /// <summary>Outer padding of a standalone card or modal.</summary>
    public const float CardPadding = 20f;

    /// <summary>Outer gutter of a full-screen menu screen.</summary>
    public const float MenuGutter = 24f;
}
