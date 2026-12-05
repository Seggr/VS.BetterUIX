using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixDrawerPlacementTests
{
    // Default scenario: 1000 x 800 screen, 200 x 300 drawer, 20 x 60 tab (needed = 220).
    private const float SW = 1000f;
    private const float SH = 800f;
    private const float DW = 200f;
    private const float DH = 300f;
    private const float TW = 20f;
    private const float TH = 60f;

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static void AssertAllFinite(UixRect r)
    {
        Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
        Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
    }

    private static UixDrawerPlacementResult Place(UixRect window) => UixDrawerPlacement.Compute(window, DW, DH, TW, TH, SW, SH);

    // ---------- ChooseSide ----------

    [Theory]
    [InlineData(100f, 400f, 220f, 1000f, UixDrawerSide.Right)] // room right 500 fits
    [InlineData(600f, 400f, 220f, 1000f, UixDrawerSide.Left)] // flush right, room left 600 fits
    [InlineData(0f, 780f, 220f, 1000f, UixDrawerSide.Right)] // room right == needed fits
    [InlineData(220f, 790f, 220f, 1000f, UixDrawerSide.Left)] // room right short, room left == needed fits
    [InlineData(100f, 750f, 220f, 1000f, UixDrawerSide.Right)] // neither fits, right 150 > left 100
    [InlineData(150f, 750f, 220f, 1000f, UixDrawerSide.Left)] // neither fits, left 150 > right 100
    [InlineData(125f, 750f, 220f, 1000f, UixDrawerSide.Right)] // neither fits, tie -> Right
    [InlineData(300f, 400f, 220f, 1000f, UixDrawerSide.Right)] // both fit -> Right preferred
    public void ChooseSide_FollowsRule(float windowX, float windowWidth, float needed, float screenWidth, UixDrawerSide expected)
    {
        Assert.Equal(expected, UixDrawerPlacement.ChooseSide(windowX, windowWidth, needed, screenWidth));
    }

    // ---------- Compute: side selection and horizontal placement ----------

    [Fact]
    public void Compute_FitsRight_DrawerFlushWithWindowRight_TabRightOfDrawer()
    {
        var window = new UixRect(100f, 100f, 400f, 500f);
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        AssertRect(new UixRect(500f, 100f, DW, DH), r.Drawer);
        Assert.Equal(window.Right, r.Drawer.X, 4);
        AssertRect(new UixRect(700f, 220f, TW, TH), r.Tab); // 100 + floor((300 - 60) / 2)
        Assert.Equal(r.Drawer.Right, r.Tab.X, 4);
        AssertRect(new UixRect(500f, 320f, TW, TH), r.CollapsedTab); // 100 + floor((500 - 60) / 2)
    }

    [Fact]
    public void Compute_WindowFlushToScreenRight_FlipsLeft()
    {
        var window = new UixRect(600f, 100f, 400f, 500f);
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Left, r.Side);
        AssertRect(new UixRect(400f, 100f, DW, DH), r.Drawer);
        Assert.Equal(window.X, r.Drawer.Right, 4);
        AssertRect(new UixRect(380f, 220f, TW, TH), r.Tab);
        Assert.Equal(r.Drawer.X, r.Tab.Right, 4); // tab sits left of the drawer
        AssertRect(new UixRect(580f, 320f, TW, TH), r.CollapsedTab);
        Assert.Equal(window.X, r.CollapsedTab.Right, 4);
    }

    [Fact]
    public void Compute_NeitherFits_MoreRoomRight_ClampedInsideScreen()
    {
        var window = new UixRect(100f, 50f, 750f, 400f); // room right 150, room left 100
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        Assert.Equal(780f, r.Drawer.X, 4);
        Assert.Equal(980f, r.Tab.X, 4);
        Assert.Equal(SW, r.Drawer.X + DW + TW, 4);
        Assert.Equal(SW, r.Tab.Right, 4);
        // The collapsed tab stays on the window edge (unclamped).
        Assert.Equal(window.Right, r.CollapsedTab.X, 4);
    }

    [Fact]
    public void Compute_NeitherFits_MoreRoomLeft_TabClampedToZero()
    {
        var window = new UixRect(150f, 50f, 750f, 400f); // room right 100, room left 150
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Left, r.Side);
        Assert.Equal(0f, r.Tab.X, 4);
        Assert.Equal(TW, r.Drawer.X, 4);
        Assert.Equal(r.Drawer.X, r.Tab.Right, 4);
        Assert.Equal(window.X - TW, r.CollapsedTab.X, 4);
    }

    [Fact]
    public void Compute_NeitherFits_TieGoesRight()
    {
        var window = new UixRect(125f, 50f, 750f, 400f); // room right 125 == room left 125
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        Assert.Equal(780f, r.Drawer.X, 4);
        Assert.Equal(SW, r.Tab.Right, 4);
    }

    [Fact]
    public void Compute_RoomRightExactlyNeeded_FitsRightWithoutClamping()
    {
        var window = new UixRect(0f, 0f, 780f, 400f); // room right 220 == needed
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        Assert.Equal(window.Right, r.Drawer.X, 4);
        Assert.Equal(SW, r.Tab.Right, 4);
    }

    [Fact]
    public void Compute_RoomLeftExactlyNeeded_FitsLeftWithoutClamping()
    {
        var window = new UixRect(220f, 0f, 790f, 400f); // room right -10, room left 220 == needed
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Left, r.Side);
        Assert.Equal(window.X, r.Drawer.Right, 4);
        Assert.Equal(0f, r.Tab.X, 4);
    }

    [Fact]
    public void Compute_WindowOffScreenLeft_DrawerClampedToZero()
    {
        var window = new UixRect(-500f, 100f, 400f, 500f); // window.Right = -100
        var r = Place(window);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        Assert.Equal(0f, r.Drawer.X, 4);
        Assert.Equal(DW, r.Tab.X, 4);
        Assert.Equal(-100f, r.CollapsedTab.X, 4); // attached to the window, unclamped
    }

    [Fact]
    public void Compute_GroupWiderThanScreen_Right_StartsAtZero()
    {
        var r = UixDrawerPlacement.Compute(new UixRect(0f, 0f, 100f, 100f), DW, DH, TW, TH, 150f, SH);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        Assert.Equal(0f, r.Drawer.X, 4);
        Assert.Equal(DW, r.Tab.X, 4);
    }

    [Fact]
    public void Compute_GroupWiderThanScreen_Left_StartsAtZero()
    {
        var r = UixDrawerPlacement.Compute(new UixRect(100f, 0f, 50f, 100f), DW, DH, TW, TH, 150f, SH);

        Assert.Equal(UixDrawerSide.Left, r.Side);
        Assert.Equal(0f, r.Tab.X, 4);
        Assert.Equal(TW, r.Drawer.X, 4);
    }

    // ---------- Compute: vertical placement ----------

    [Fact]
    public void Compute_WindowBelowScreen_DrawerYClampedToScreenBottom()
    {
        var window = new UixRect(100f, 700f, 400f, 500f);
        var r = Place(window);

        Assert.Equal(SH - DH, r.Drawer.Y, 4);
        Assert.Equal(SH - DH + 120f, r.Tab.Y, 4);
        Assert.Equal(700f + 220f, r.CollapsedTab.Y, 4); // unclamped
    }

    [Fact]
    public void Compute_NegativeWindowY_DrawerYClampedToZero()
    {
        var window = new UixRect(100f, -50f, 400f, 500f);
        var r = Place(window);

        Assert.Equal(0f, r.Drawer.Y, 4);
        Assert.Equal(120f, r.Tab.Y, 4);
        Assert.Equal(-50f + 220f, r.CollapsedTab.Y, 4); // unclamped
    }

    [Fact]
    public void Compute_DrawerTallerThanScreen_DrawerYZero()
    {
        var r = UixDrawerPlacement.Compute(new UixRect(100f, 50f, 400f, 500f), DW, 900f, TW, TH, SW, SH);

        Assert.Equal(0f, r.Drawer.Y, 4);
    }

    [Fact]
    public void Compute_TabYIsFloored()
    {
        // (301 - 60) / 2 = 120.5 -> 120; collapsed (501 - 60) / 2 = 220.5 -> 220.
        var r = UixDrawerPlacement.Compute(new UixRect(100f, 100f, 400f, 501f), DW, 301f, TW, TH, SW, SH);

        Assert.Equal(220f, r.Tab.Y, 4);
        Assert.Equal(320f, r.CollapsedTab.Y, 4);
    }

    [Fact]
    public void Compute_TabTallerThanDrawer_TabYFlooredTowardNegative()
    {
        // (50 - 61) / 2 = -5.5 -> floor -6 (not truncated to -5).
        var r = UixDrawerPlacement.Compute(new UixRect(100f, 100f, 400f, 50f), DW, 50f, TW, 61f, SW, SH);

        Assert.Equal(94f, r.Tab.Y, 4);
        Assert.Equal(94f, r.CollapsedTab.Y, 4);
    }

    // ---------- Compute: defensive input handling ----------

    [Fact]
    public void Compute_NonFiniteAndNegativeInputs_TreatedAsZero()
    {
        var window = new UixRect(float.NaN, float.PositiveInfinity, -10f, float.NaN);
        var r = UixDrawerPlacement.Compute(window, -200f, float.NaN, float.NegativeInfinity, -60f, SW, SH);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        AssertRect(new UixRect(0f, 0f, 0f, 0f), r.Drawer);
        AssertRect(new UixRect(0f, 0f, 0f, 0f), r.Tab);
        AssertRect(new UixRect(0f, 0f, 0f, 0f), r.CollapsedTab);
    }

    [Fact]
    public void Compute_NegativeDrawerWidth_TreatedAsZero()
    {
        var r = UixDrawerPlacement.Compute(new UixRect(100f, 100f, 400f, 500f), -200f, DH, TW, TH, SW, SH);

        Assert.Equal(UixDrawerSide.Right, r.Side);
        AssertRect(new UixRect(500f, 100f, 0f, DH), r.Drawer);
        AssertRect(new UixRect(500f, 220f, TW, TH), r.Tab);
    }

    [Fact]
    public void Compute_NaNScreenSize_TreatedAsZero_StaysFiniteAndNonNegativeX()
    {
        var r = UixDrawerPlacement.Compute(new UixRect(100f, 100f, 400f, 500f), DW, DH, TW, TH, float.NaN, float.NaN);

        // sw = 0: room right -500, room left 100 -> Left; group clamped to x 0; sh = 0 -> drawer y 0.
        Assert.Equal(UixDrawerSide.Left, r.Side);
        Assert.Equal(0f, r.Tab.X, 4);
        Assert.Equal(TW, r.Drawer.X, 4);
        Assert.Equal(0f, r.Drawer.Y, 4);
        AssertAllFinite(r.Drawer);
        AssertAllFinite(r.Tab);
        AssertAllFinite(r.CollapsedTab);
    }
}
