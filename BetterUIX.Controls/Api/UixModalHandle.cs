using BetterUIX.Controls.Controls;

namespace BetterUIX.Api;

/// <summary>
/// A modal opened through <see cref="BetterUixApi.OpenModal"/>. Opening happens on the main thread, so right after a call from
/// another thread the handle is <see cref="IsPending"/>; <see cref="Close"/> works in either state (a pending modal then never opens).
/// </summary>
public sealed class UixModalHandle
{
    private readonly object gate = new();
    private UixModalDialog? dialog;
    private bool closeRequested;
    private bool finished;

    internal UixModalHandle(int id, string modId)
    {
        Id = id;
        ModId = modId;
    }

    /// <summary>Session-unique modal id (also the <c>id</c> in event bus payloads).</summary>
    public int Id { get; }

    /// <summary>The owning mod (normalised).</summary>
    public string ModId { get; }

    /// <summary>Queued for the main thread and not opened (or failed / cancelled) yet.</summary>
    public bool IsPending
    {
        get
        {
            lock (gate)
            {
                return dialog is null && !finished && !closeRequested;
            }
        }
    }

    /// <summary>On screen and not closing.</summary>
    public bool IsOpen
    {
        get
        {
            UixModalDialog? d;
            lock (gate)
            {
                d = dialog;
            }
            return d is not null && d.IsOpened() && !d.IsClosing;
        }
    }

    /// <summary>Closes the modal (animated, reason Programmatic); a pending one never opens. Any thread.</summary>
    public void Close()
    {
        UixModalDialog? d;
        lock (gate)
        {
            closeRequested = true;
            d = dialog;
        }
        if (d is not null)
        {
            BetterUixApi.RunOnMainThread(() => d.Close(UixModalCloseReason.Programmatic), "betteruix-api-modal-close");
        }
    }

    /// <summary>Whether <see cref="Close"/> was called before the dialog existed (the opener then skips it).</summary>
    internal bool CloseRequested
    {
        get
        {
            lock (gate)
            {
                return closeRequested;
            }
        }
    }

    internal void Attach(UixModalDialog? opened)
    {
        lock (gate)
        {
            dialog = opened;
            if (opened is null)
            {
                finished = true;
            }
        }
    }

    internal void MarkFinished()
    {
        lock (gate)
        {
            finished = true;
            dialog = null;
        }
    }
}
