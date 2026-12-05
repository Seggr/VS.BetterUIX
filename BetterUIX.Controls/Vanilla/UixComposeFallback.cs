using System;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The "never leave a broken dialog" rule of the tier C replacing prefixes as one testable decision: run the BetterUIX compose and
/// tell the prefix whether vanilla's own compose must run instead. Any exception of the compose (and of the failure handler
/// itself: logging must not take the fallback down) means vanilla. Used where a broken dialog would block play (the first-join
/// character creation).
/// </summary>
public static class UixComposeFallback
{
    /// <summary>
    /// Runs <paramref name="compose"/>; returns true when it completed (skip vanilla), false when it threw (run vanilla). On a throw
    /// <paramref name="onFailure"/> receives the exception; an exception of <paramref name="onFailure"/> is swallowed.
    /// </summary>
    public static bool TryCompose(Action compose, Action<Exception>? onFailure)
    {
        ArgumentNullException.ThrowIfNull(compose);
        try
        {
            compose();
            return true;
        }
        catch (Exception ex)
        {
            try
            {
                onFailure?.Invoke(ex);
            }
            catch
            {
                // The fallback to vanilla must happen even when reporting the failure fails.
            }
            return false;
        }
    }
}
