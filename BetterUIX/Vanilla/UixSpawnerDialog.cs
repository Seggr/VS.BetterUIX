using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>The spawner config's values and handlers (shared by the dialog and the showcase).</summary>
internal sealed record SpawnerContent(string[] EntityCodes, string[] EntityNames, Action<string>? OnDimensionsChanged, ActionConsumable? OnClose,
    ActionConsumable? OnSave);

/// <summary>
/// Composes the BetterUIX spawner config (batch 7c, <see cref="GuiDialogSpawner"/>, composer <c>spawnwerconfig</c>, sic) in two columns
/// (<see cref="UixSpawnerLayout"/>, approved deviation) with every vanilla key and a castable type: the 17 number fields = <see cref="UixNumberEditor"/>
/// (the area and climate fields call vanilla's <c>OnDimensionsChanged</c>, which highlights the area), <c>entityCode</c> = multi-select
/// <see cref="UixDropDown"/>, <c>playerRangeMode</c> / <c>climateMode</c> = <see cref="UixDropDown"/>, <c>primerSwitch</c> / <c>rechargeMode</c> =
/// vanilla <see cref="GuiElementSwitch"/> (tier B restyle). Vanilla's public <c>UpdateFromServer</c> and private <c>OnButtonSave</c> read them
/// unchanged. Exceptions propagate to <see cref="SpawnerDialogPatch"/> (vanilla's compose then runs).
/// </summary>
internal static class UixSpawnerDialog
{
    public const string ComposerKey = "spawnwerconfig";

    // Vanilla keys.
    public const string EntityCodeKey = "entityCode";
    public const string PlayerRangeModeKey = "playerRangeMode";
    public const string MinPlayerRangeKey = "minPlayerRange";
    public const string MaxPlayerRangeKey = "maxPlayerRange";
    public const string IntervalKey = "interval";
    public const string MaxEntitiesKey = "maxentities";
    public const string SpawnCountKey = "spawncount";
    public const string PrimerSwitchKey = "primerSwitch";
    public const string RechargeModeKey = "rechargeMode";
    public const string ChargeCapacityKey = "chargeCapacity";
    public const string RechargePerHourKey = "rechargePerHour";
    public const string ClimateModeKey = "climateMode";

    /// <summary>The area fields (X1 Y1 Z1 / X2 Y2 Z2), vanilla keys and labels.</summary>
    public static readonly string[] AreaKeys = { "x1", "y1", "z1", "x2", "y2", "z2" };

    public static readonly string[] AreaLabels = { "X1", "Y1", "Z1", "X2", "Y2", "Z2" };

    /// <summary>The climate fields (MinRain MaxRain / MinTemp MaxTemp), vanilla keys.</summary>
    public static readonly string[] ClimateKeys = { "minRain", "maxRain", "minTemp", "maxTemp" };

    public static string[] ClimateLabels => new[] { L("minrain", "MinRain"), L("maxrain", "MaxRain"), L("mintemp", "MinTemp"), L("maxtemp", "MaxTemp") };

    /// <summary>Every number field key (17), for theme rebuilds.</summary>
    public static readonly string[] NumberKeys = AreaKeys.Concat(ClimateKeys)
        .Concat(new[] { MinPlayerRangeKey, MaxPlayerRangeKey, IntervalKey, MaxEntitiesKey, SpawnCountKey, ChargeCapacityKey, RechargePerHourKey }).ToArray();

    // Vanilla's hardcoded strings, translated here (in English: vanilla's wording, typo included).
    private static string L(string id, string english) => UixSettingsPages.L("spawner-" + id, english);

    public static string EntitiesLabel => L("entities", "Entities to spawn");
    public static string AreaLabel => L("area", "Spawn area dimensions");
    public static string RangeModeLabel => L("rangemode", "Player range mode");
    public static string MinRangeLabel => L("minrange", "Minimum player range");
    public static string MaxRangeLabel => L("maxrange", "Maximum player range");
    public static string IntervalLabel => L("interval", "Spawn Interval (ingame hours)");
    public static string MaxEntitiesLabel => L("maxentities", "Max concurrent entities to spawn");
    public static string SpawnCountLabel => L("spawncount", "Spawn 'x' entities, then remove block. Also used when worldgen climate is not suitable. Put 0 for infinite");
    public static string PrimerLabel => L("primer", "Begin spawning only after being imported");
    public static string RechargeLabel => L("recharge", "Slowly recharge before spawning more entities");
    public static string MaxChargeLabel => L("maxcharge", "Max charge");
    public static string RechargeRateLabel => L("rechargerate", "Recharge rate per hour");
    public static string ClimateLabel => L("climate", "Climate conditions");

    public static readonly string[] RangeModeValues = { "0", "1", "2", "3" };

    public static string[] RangeModeNames => new[]
    {
        L("range-ignore", "Ignore player"), L("range-near", "Spawn only when player is within minum range"),
        L("range-far", "Spawn only when player is outside maximum range"),
        L("range-between", "Spawn only when player is outside minimum range but within maximum range"),
    };

    public static readonly string[] ClimateModeValues = { "0", "1", "2" };

    public static string[] ClimateModeNames => new[]
    {
        L("climate-ignore", "Ignore climate conditions"), L("climate-season", "Season affected climate conditions"), L("climate-worldgen", "Worldgen climate values"),
    };

    // Our keys.
    private const string Prefix = "betteruix-spawner-";

    // ---------- vanilla members ----------

    public static readonly MethodInfo? ComposeMethod = AccessTools.DeclaredMethod(typeof(GuiDialogSpawner), "Compose", Type.EmptyTypes);
    public static readonly MethodInfo? DimensionsChangedMethod = AccessTools.DeclaredMethod(typeof(GuiDialogSpawner), "OnDimensionsChanged", new[] { typeof(string) });
    public static readonly MethodInfo? CloseMethod = AccessTools.DeclaredMethod(typeof(GuiDialogSpawner), "OnButtonClose", Type.EmptyTypes);
    public static readonly MethodInfo? SaveMethod = AccessTools.DeclaredMethod(typeof(GuiDialogSpawner), "OnButtonSave", Type.EmptyTypes);
    public static readonly MethodInfo? UpdateMethod = AccessTools.DeclaredMethod(typeof(GuiDialogSpawner), nameof(GuiDialogSpawner.UpdateFromServer),
        new[] { typeof(BESpawnerData) });

    /// <summary>The first vanilla member the conversion needs that was not found (another game version), or null.</summary>
    public static string? MissingMember()
    {
        (string Name, MemberInfo? Member)[] members =
        {
            ("GuiDialogSpawner.Compose", ComposeMethod), ("GuiDialogSpawner.OnDimensionsChanged", DimensionsChangedMethod),
            ("GuiDialogSpawner.OnButtonClose", CloseMethod), ("GuiDialogSpawner.OnButtonSave", SaveMethod), ("GuiDialogSpawner.UpdateFromServer", UpdateMethod),
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    /// <summary>Vanilla's creature list (the same query and order as <c>GuiDialogSpawner.Compose</c>; butterflies excluded).</summary>
    public static (string[] Codes, string[] Names) Entities(ICoreClientAPI capi)
    {
        var codes = new List<string>();
        var names = new List<string>();
        IEnumerable<EntityProperties> types = capi.World.SearchItems(new AssetLocation("*", "creature*"))
            .Select(item => new AssetLocation(item.Code.Domain, item.CodeEndWithoutParts(1)))
            .Select(location => capi.World.GetEntityType(location))
            .OfType<EntityProperties>()
            .OrderBy(type => Lang.Get("item-creature-" + type.Code.Path))
            .OrderBy(type => type.Code.FirstCodePart());
        foreach (EntityProperties type in types)
        {
            if (!type.Code.Path.Contains("butterfly"))
            {
                codes.Add(type.Code.ToString());
                names.Add(Lang.GetMatching("item-creature-" + type.Code.Path));
            }
        }
        return (codes.ToArray(), names.ToArray());
    }

    /// <summary>
    /// Composes ours like vanilla's <c>Compose</c> (clear, build, install, <c>UpdateFromServer(spawnerData)</c>). Returns false without touching
    /// the dialog when there are no creatures (vanilla then composes nothing either).
    /// </summary>
    public static bool Compose(GuiDialogSpawner dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        (string[] codes, string[] names) = Entities(capi);
        if (names.Length == 0)
        {
            return false;
        }
        UixTheme theme = UixMachineDialogs.Theme();
        UixSpawnerGeometry g = Geometry(theme);
        var content = new SpawnerContent(codes, names, UixMachineDialogs.Bind<Action<string>>(dialog, DimensionsChangedMethod!),
            UixMachineDialogs.Bind<ActionConsumable>(dialog, CloseMethod!), UixMachineDialogs.Bind<ActionConsumable>(dialog, SaveMethod!));
        dialog.ClearComposers();
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, ComposerKey, UixMachineDialogs.Placement(EnumDialogArea.RightMiddle, -20, 0), g.Width, g.Height,
            dialog.DialogTitle ?? "", () => dialog.TryClose(), log);
        AddContent(composer, g, ToolDialogOrigin.Dialog, content);
        dialog.SingleComposer = composer.Compose();
        dialog.UpdateFromServer(dialog.spawnerData);
        return true;
    }

    public static UixSpawnerGeometry Geometry(UixTheme theme)
    {
        float area = AreaLabels.Max(l => UixCreativeToolDialogs.LabelWidth(l, theme));
        float climate = ClimateLabels.Max(l => UixCreativeToolDialogs.LabelWidth(l, theme));
        float spawnCount = (float)Math.Ceiling(UixLabel.Measure(SpawnCountLabel, UixTextSize.Sm, null, UixSpawnerLayout.ColumnWidth, theme).Height);
        return UixSpawnerLayout.Compute(UixCreativeToolDialogs.LabelHeight(theme), UixCreativeToolDialogs.ControlHeight(theme), spawnCount, area, climate,
            UixCreativeToolDialogs.ButtonWidth(Lang.Get("general-close"), theme), UixCreativeToolDialogs.ButtonWidth(Lang.Get("general-save"), theme));
    }

    /// <summary>Adds every field at <paramref name="o"/> (dialog: vanilla keys; showcase: offset + key suffix). Values are set afterwards (UpdateFromServer).</summary>
    public static void AddContent(GuiComposer composer, UixSpawnerGeometry g, ToolDialogOrigin o, SpawnerContent content)
    {
        // Left column: what and where.
        Label(composer, EntitiesLabel, g.EntitiesLabel, o, "entities");
        composer.AddUixMultiSelectDropDown(content.EntityCodes, content.EntityNames, 0, null, o.Bounds(g.Entities), o.Key(EntityCodeKey));
        Label(composer, AreaLabel, g.AreaLabel, o, "area");
        for (int i = 0; i < AreaKeys.Length; i++)
        {
            Label(composer, AreaLabels[i], g.AreaLabels[i], o, "area-" + i);
            composer.AddUixNumberEditor(o.Bounds(g.AreaInputs[i]), content.OnDimensionsChanged, o.Key(AreaKeys[i]));
        }
        Label(composer, RangeModeLabel, g.RangeModeLabel, o, "rangemode");
        composer.AddUixDropDown(RangeModeValues, RangeModeNames, 0, null, o.Bounds(g.RangeMode), o.Key(PlayerRangeModeKey));
        Label(composer, MinRangeLabel, g.MinRangeLabel, o, "minrange");
        composer.AddUixNumberEditor(o.Bounds(g.MinRange), null, o.Key(MinPlayerRangeKey));
        Label(composer, MaxRangeLabel, g.MaxRangeLabel, o, "maxrange");
        composer.AddUixNumberEditor(o.Bounds(g.MaxRange), null, o.Key(MaxPlayerRangeKey));
        string[] climateLabels = ClimateLabels;
        Label(composer, ClimateLabel, g.ClimateModeLabel, o, "climatemode");
        composer.AddUixDropDown(ClimateModeValues, ClimateModeNames, 0, null, o.Bounds(g.ClimateMode), o.Key(ClimateModeKey));
        for (int i = 0; i < ClimateKeys.Length; i++)
        {
            Label(composer, climateLabels[i], g.ClimateLabels[i], o, "climate-" + i);
            composer.AddUixNumberEditor(o.Bounds(g.ClimateInputs[i]), content.OnDimensionsChanged, o.Key(ClimateKeys[i]));
        }

        // Right column: when and how many.
        Label(composer, IntervalLabel, g.IntervalLabel, o, "interval");
        composer.AddUixNumberEditor(o.Bounds(g.Interval), null, o.Key(IntervalKey));
        Label(composer, MaxEntitiesLabel, g.MaxEntitiesLabel, o, "maxentities");
        composer.AddUixNumberEditor(o.Bounds(g.MaxEntities), null, o.Key(MaxEntitiesKey));
        Label(composer, SpawnCountLabel, g.SpawnCountLabel, o, "spawncount");
        composer.AddUixNumberEditor(o.Bounds(g.SpawnCount), null, o.Key(SpawnCountKey));
        composer.AddSwitch(null!, o.Bounds(g.PrimerSwitch), o.Key(PrimerSwitchKey), UixSpawnerLayout.SwitchSize);
        Label(composer, PrimerLabel, g.PrimerLabel, o, "primer");
        composer.AddSwitch(null!, o.Bounds(g.RechargeSwitch), o.Key(RechargeModeKey), UixSpawnerLayout.SwitchSize);
        Label(composer, RechargeLabel, g.RechargeLabel, o, "recharge");
        Label(composer, MaxChargeLabel, g.MaxChargeLabel, o, "maxcharge");
        composer.AddUixNumberEditor(o.Bounds(g.MaxCharge), null, o.Key(ChargeCapacityKey));
        Label(composer, RechargeRateLabel, g.RechargeRateLabel, o, "rechargerate");
        composer.AddUixNumberEditor(o.Bounds(g.RechargeRate), null, o.Key(RechargePerHourKey));

        composer.AddUixButton(Lang.Get("general-close"), content.OnClose, o.Bounds(g.Close), UixButtonVariant.Outline, key: o.Key(Prefix + "close"));
        composer.AddUixButton(Lang.Get("general-save"), content.OnSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(Prefix + "save"));
    }

    private static void Label(GuiComposer composer, string text, BetterUIX.Controls.Rendering.UixRect rect, ToolDialogOrigin o, string id)
        => composer.AddUixLabel(text, o.Bounds(rect), UixTextSize.Sm, key: o.Key(Prefix + id + "-label"));

    // ---------- theme rebuild ----------

    /// <summary>The user's unsaved edits of an open spawner dialog (kept across a theme rebuild).</summary>
    internal sealed record SpawnerEdits(Dictionary<string, string> Numbers, bool Primer, bool Recharge, string[] Entities, int RangeMode, int ClimateMode);

    public static SpawnerEdits Capture(GuiComposer composer)
    {
        var numbers = new Dictionary<string, string>();
        foreach (string key in NumberKeys)
        {
            if (composer.GetElement(key) is GuiElementNumberInput input)
            {
                numbers[key] = input.GetText();
            }
        }
        return new SpawnerEdits(numbers,
            (composer.GetElement(PrimerSwitchKey) as GuiElementSwitch)?.On ?? false,
            (composer.GetElement(RechargeModeKey) as GuiElementSwitch)?.On ?? false,
            (composer.GetElement(EntityCodeKey) as GuiElementDropDown)?.SelectedValues ?? Array.Empty<string>(),
            (composer.GetElement(PlayerRangeModeKey) as GuiElementDropDown)?.SelectedIndices is { Length: > 0 } r ? r[0] : 0,
            (composer.GetElement(ClimateModeKey) as GuiElementDropDown)?.SelectedIndices is { Length: > 0 } c ? c[0] : 0);
    }

    public static void Restore(GuiComposer composer, SpawnerEdits edits)
    {
        foreach ((string key, string text) in edits.Numbers)
        {
            composer.GetNumberInput(key)?.SetValue(text);
        }
        composer.GetSwitch(PrimerSwitchKey)?.SetValue(edits.Primer);
        composer.GetSwitch(RechargeModeKey)?.SetValue(edits.Recharge);
        composer.GetDropDown(EntityCodeKey)?.SetSelectedValue(edits.Entities);
        composer.GetDropDown(PlayerRangeModeKey)?.SetSelectedIndex(edits.RangeMode);
        composer.GetDropDown(ClimateModeKey)?.SetSelectedIndex(edits.ClimateMode);
    }
}
