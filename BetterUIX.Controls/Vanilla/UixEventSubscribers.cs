using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Where the handler of a vanilla event comes from.</summary>
public enum UixSubscriberOrigin
{
    /// <summary>The game itself (<see cref="UixEventSubscribers.VanillaAssemblies"/>).</summary>
    Vanilla,

    /// <summary>BetterUIX: the running BetterUIX assemblies themselves, matched by identity (<see cref="UixEventSubscribers.Classify(string?, string?, IEnumerable{string}?)"/>).</summary>
    Own,

    /// <summary>Any other mod, or an assembly that could not be named.</summary>
    Foreign,
}

/// <summary>One handler subscribed to a vanilla event.</summary>
/// <param name="Assembly">Simple name of the assembly that declares the handler's method (null when unknown).</param>
/// <param name="Owner">The mod id that ships that assembly (null when no loaded mod claims it).</param>
/// <param name="Handler">Display name of the handler, e.g. <c>Gourmand.Gui.PlayerStatsDialog.Compose</c>.</param>
/// <param name="Origin">
/// The origin decided by the caller from the real assemblies (method and target, <see cref="UixEventSubscribers.Combine"/>); null =
/// derived from <paramref name="Assembly"/> by name (<see cref="UixEventSubscribers.Classify(string?)"/>: vanilla or foreign, never own).
/// </param>
public sealed record UixEventSubscriber(string? Assembly, string? Owner, string Handler, UixSubscriberOrigin? Origin = null)
{
    /// <summary>The name to report: the mod id, else the assembly name, else <see cref="UixBypassedHooks.UnknownOwner"/>.</summary>
    public string DisplayOwner => !string.IsNullOrWhiteSpace(Owner) ? Owner.Trim()
        : !string.IsNullOrWhiteSpace(Assembly) ? Assembly.Trim()
        : UixBypassedHooks.UnknownOwner;

    /// <summary><see cref="Origin"/> when set, else <see cref="UixEventSubscribers.Classify(string?)"/> of <see cref="Assembly"/>.</summary>
    public UixSubscriberOrigin EffectiveOrigin => Origin ?? UixEventSubscribers.Classify(Assembly);
}

/// <summary>
/// Classifies the handlers of a vanilla event by the assemblies behind them (pure, Harmony-free). Mods that subscribe to a vanilla
/// event through public API (e.g. <c>GuiDialogCharacterBase.ComposeExtraGuis</c>) expect the vanilla composers they then read; a
/// BetterUIX feature that replaces those composers yields to them (<see cref="ForeignHandlers"/> feeds
/// <see cref="UixCompatClassifier.Decide"/> as <see cref="UixPatchKind.EventHandler"/> entries). Compare: <see cref="UixBypassedHooks"/>
/// for Harmony patches that a replacing prefix skips.
/// </summary>
public static class UixEventSubscribers
{
    /// <summary>The game's own assemblies (simple names, case-insensitive).</summary>
    public static IReadOnlyList<string> VanillaAssemblies { get; } =
        new[] { "VintagestoryAPI", "VintagestoryLib", "VSEssentials", "VSSurvivalMod", "VSCreativeMod" };

    /// <summary>
    /// The simple names BetterUIX's assemblies carry (the library is compiled into BetterUIX.dll; its own name is listed for the test
    /// host). A name alone never makes a handler <see cref="UixSubscriberOrigin.Own"/>: another mod may embed or fork an assembly of
    /// that name, so own also needs a matching identity (<see cref="Classify(string?, string?, IEnumerable{string}?)"/>).
    /// </summary>
    public static IReadOnlyList<string> OwnAssemblies { get; } = new[] { "BetterUIX", "BetterUIX.Controls" };

    /// <summary>
    /// The identity token of one loaded assembly build: its full name plus its manifest module's version id (MVID, new for every
    /// compilation), so a separately built assembly with the same name and version never matches. Blank parts stay empty.
    /// </summary>
    public static string Identity(string? fullName, Guid moduleVersionId) => (fullName ?? string.Empty).Trim() + "#" + moduleVersionId.ToString("N");

    /// <summary>
    /// The origin by simple name only: <see cref="UixSubscriberOrigin.Vanilla"/> for <see cref="VanillaAssemblies"/>, otherwise
    /// <see cref="UixSubscriberOrigin.Foreign"/> (blank included; surrounding blanks ignored). Never <see cref="UixSubscriberOrigin.Own"/>.
    /// </summary>
    public static UixSubscriberOrigin Classify(string? assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            return UixSubscriberOrigin.Foreign;
        }
        string name = assemblyName.Trim();
        return VanillaAssemblies.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase))
            ? UixSubscriberOrigin.Vanilla
            : UixSubscriberOrigin.Foreign;
    }

    /// <summary>
    /// The origin of an assembly: <see cref="UixSubscriberOrigin.Own"/> when <paramref name="identity"/> (see <see cref="Identity"/>) is
    /// one of <paramref name="ownIdentities"/> (ordinal) and its name is one of <see cref="OwnAssemblies"/>; otherwise
    /// <see cref="Classify(string?)"/> by name.
    /// </summary>
    public static UixSubscriberOrigin Classify(string? assemblyName, string? identity, IEnumerable<string>? ownIdentities)
    {
        if (!string.IsNullOrWhiteSpace(identity) && !string.IsNullOrWhiteSpace(assemblyName) && ownIdentities is not null
            && ownIdentities.Any(o => string.Equals(o, identity, StringComparison.Ordinal))
            && OwnAssemblies.Any(a => string.Equals(a, assemblyName.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return UixSubscriberOrigin.Own;
        }
        return Classify(assemblyName);
    }

    /// <summary>
    /// The origin of a handler from the origins of its method's assembly and of its target's type assembly (null target = static:
    /// pass <paramref name="method"/> twice): foreign when either is foreign, else own when either is own, else vanilla.
    /// </summary>
    public static UixSubscriberOrigin Combine(UixSubscriberOrigin method, UixSubscriberOrigin target)
        => method == UixSubscriberOrigin.Foreign || target == UixSubscriberOrigin.Foreign ? UixSubscriberOrigin.Foreign
            : method == UixSubscriberOrigin.Own || target == UixSubscriberOrigin.Own ? UixSubscriberOrigin.Own
            : UixSubscriberOrigin.Vanilla;

    /// <summary>
    /// The foreign subscribers only (<see cref="UixEventSubscriber.EffectiveOrigin"/>; input order, nulls skipped), without those whose
    /// <see cref="UixEventSubscriber.DisplayOwner"/> is in <paramref name="ignoreOwners"/> (case-insensitive, blanks ignored; the yield
    /// policy's <c>CompatIgnoreOwners</c>).
    /// </summary>
    public static IReadOnlyList<UixEventSubscriber> Foreign(IEnumerable<UixEventSubscriber?>? subscribers, IEnumerable<string>? ignoreOwners = null)
    {
        var ignored = new HashSet<string>(
            (ignoreOwners ?? Enumerable.Empty<string>()).Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.Trim()),
            StringComparer.OrdinalIgnoreCase);
        return (subscribers ?? Enumerable.Empty<UixEventSubscriber?>())
            .Where(s => s is not null && s.EffectiveOrigin == UixSubscriberOrigin.Foreign && !ignored.Contains(s.DisplayOwner))
            .Select(s => s!)
            .ToArray();
    }

    /// <summary>
    /// The foreign subscribers as yield-policy entries: owner = <see cref="UixEventSubscriber.DisplayOwner"/>, kind
    /// <see cref="UixPatchKind.EventHandler"/>, role <see cref="UixTargetRole.Compose"/>, target <paramref name="eventName"/>.
    /// </summary>
    public static IReadOnlyList<UixForeignPatch> ForeignHandlers(IEnumerable<UixEventSubscriber?>? subscribers, string eventName)
        => Foreign(subscribers)
            .Select(s => new UixForeignPatch(s.DisplayOwner, UixPatchKind.EventHandler, UixTargetRole.Compose, eventName))
            .ToArray();

    /// <summary>
    /// The Notification line for one foreign subscriber that makes <paramref name="feature"/> keep the vanilla window: who handles
    /// which event, that the vanilla window is kept for it, and how to force the BetterUIX one (<paramref name="force"/>, optional).
    /// </summary>
    public static string YieldMessage(string feature, string eventName, UixEventSubscriber subscriber, string? force = null)
    {
        ArgumentNullException.ThrowIfNull(subscriber);
        string text = $"[BetterUIX] '{subscriber.DisplayOwner}' handles {eventName} ({subscriber.Handler}) and expects the vanilla window there; "
            + $"{Trim(feature)} keeps the vanilla window while it is subscribed.";
        if (!string.IsNullOrWhiteSpace(force))
        {
            text += " " + Trim(force) + ".";
        }
        return text;
    }

    /// <summary>
    /// The log line for a handler of <paramref name="eventName"/> that threw (contained by BetterUIX). <paramref name="fallingBack"/>:
    /// the stats panel is switched to vanilla's window for the session as a precaution (not a claim that it caused the failure).
    /// </summary>
    public static string FailureMessage(string eventName, UixEventSubscriber subscriber, string error, bool fallingBack)
    {
        ArgumentNullException.ThrowIfNull(subscriber);
        string text = $"[BetterUIX] The {eventName} handler of '{subscriber.DisplayOwner}' ({subscriber.Handler}) threw; BetterUIX caught it "
            + $"so the game keeps running: {(error ?? string.Empty).Trim()}";
        if (fallingBack)
        {
            text += " As a precaution, the character window's stats panel is switched to the vanilla window for this session "
                + "(the window is recomposed once).";
        }
        return text;
    }

    private static string Trim(string? text) => (text ?? string.Empty).Trim().TrimEnd('.');
}
