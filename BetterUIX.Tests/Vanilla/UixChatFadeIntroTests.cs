using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic chat fade at world entry (FEAT-0077): <see cref="UixChatFade.Suppress"/> holds the chat at alpha 0 through
/// <see cref="UixChatFade.Opened(bool)"/> and activity during the intro; focus lifts it at once; after the intro new activity (vanilla's idle
/// time dropping by more than <see cref="UixChatFade.ActivityDropSeconds"/>), a fresh open or auto-hide off lifts it and the chat fades in;
/// <c>Reset</c> clears it; the overloads without <c>introActive</c> behave as before.
/// </summary>
public class UixChatFadeIntroTests
{
    private const float Dt = 0.01f;

    /// <summary>Unfocused frames with vanilla's idle time rising from <paramref name="fromIdle"/> by <see cref="Dt"/> per frame.</summary>
    private static float Rising(UixChatFade chat, float fromIdle, int frames, bool intro, bool autoHide = true)
    {
        float alpha = chat.Alpha;
        for (int i = 0; i < frames; i++)
        {
            alpha = chat.Advance(Dt, false, autoHide, fromIdle + i * Dt, intro);
        }
        return alpha;
    }

    /// <summary>Asserts the chat fades in monotonically from (near) 0 and is fully shown within 16 frames (0.16 s &gt; the 0.15 s fade-in).</summary>
    private static void AssertFadesIn(UixChatFade chat, float fromIdle, bool autoHide = true)
    {
        float previous = chat.Alpha;
        Assert.True(previous < 0.5f, $"already {previous}");
        for (int i = 0; i < 16; i++)
        {
            float a = chat.Advance(Dt, false, autoHide, fromIdle + i * Dt, false);
            Assert.True(a >= previous, $"frame {i}: {a} < {previous}");
            previous = a;
        }
        Assert.Equal(1f, chat.Alpha);
    }

    [Fact]
    public void Suppress_StartsHiddenAndSuppressed()
    {
        var chat = new UixChatFade();
        Assert.False(chat.Suppressed);
        chat.Suppress();
        Assert.True(chat.Suppressed);
        Assert.Equal(0f, chat.Alpha);
        Assert.True(chat.Track.IsHidden);
    }

    [Fact]
    public void Suppressed_StaysZero_ThroughOpenedAndActivity_DuringIntro()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        chat.Opened(introActive: true); // a join line made vanilla open the chat
        Assert.True(chat.Suppressed);
        Assert.Equal(0f, chat.Alpha);

        for (int round = 0; round < 3; round++) // each round starts with vanilla's idle time back at 0: new activity
        {
            for (int c = 0; c <= 100; c++)
            {
                Assert.Equal(0f, chat.Advance(Dt, false, true, c / 100f, introActive: true));
            }
        }
        Assert.True(chat.Suppressed);

        // Auto-hide off does not lift it during the intro either.
        Assert.Equal(0f, chat.Advance(Dt, false, false, 0.5f, introActive: true));
        Assert.True(chat.Suppressed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Focus_LiftsAtOnce(bool intro)
    {
        var chat = new UixChatFade();
        chat.Suppress();
        Assert.Equal(0f, chat.Advance(Dt, false, true, 1f, intro));
        Assert.Equal(1f, chat.Advance(Dt, true, true, 0f, intro));
        Assert.False(chat.Suppressed);
        Assert.Equal(1f, chat.Alpha);
        Assert.True(chat.Track.IsShown);

        // Losing focus does not suppress it again.
        Assert.Equal(1f, chat.Advance(Dt, false, true, 0.01f, intro));
    }

    [Fact]
    public void AfterIntro_ActivityDropAboveThreshold_Lifts_AndFadesIn()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        chat.Opened(introActive: true);
        Rising(chat, 0f, 101, intro: true); // idle 0 .. 1.0 s during the intro

        // Intro over, idle keeps rising: no activity, still suppressed.
        Assert.Equal(0f, chat.Advance(Dt, false, true, 1.01f, false));
        Assert.True(chat.Suppressed);

        // A drop of at most ActivityDropSeconds (frame jitter) does not count.
        Assert.Equal(0f, chat.Advance(Dt, false, true, 0.97f, false));
        Assert.True(chat.Suppressed);

        // A larger drop (a new line reset vanilla's timer) lifts it and the chat starts fading in.
        float a = chat.Advance(Dt, false, true, 0.97f - UixChatFade.ActivityDropSeconds - 0.01f, false);
        Assert.False(chat.Suppressed);
        Assert.InRange(a, 1e-6f, 0.5f);
        AssertFadesIn(chat, 0f);
    }

    [Fact]
    public void ActivityDuringIntro_DoesNotLiftAfterIt()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        chat.Advance(Dt, false, true, 1f, true);
        chat.Advance(Dt, false, true, 0f, true); // activity, but during the intro
        Assert.True(chat.Suppressed);

        Assert.Equal(0f, Rising(chat, 0.01f, 100, intro: false));
        Assert.True(chat.Suppressed);
    }

    [Fact]
    public void AfterIntro_OpenedFalse_Lifts_AndFadesIn()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        Rising(chat, 0f, 50, intro: true);
        Rising(chat, 0.5f, 50, intro: false);
        Assert.True(chat.Suppressed);

        chat.Opened(introActive: false);
        Assert.False(chat.Suppressed);
        Assert.Equal(0f, chat.Alpha);
        AssertFadesIn(chat, 1f); // rising idle: no activity needed
    }

    [Fact]
    public void AutoChatOff_LiftsWhenIntroEnds_AndFadesIn()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        Assert.Equal(0f, Rising(chat, 0f, 100, intro: true, autoHide: false));
        Assert.True(chat.Suppressed);

        float a = chat.Advance(Dt, false, false, 1f, false);
        Assert.False(chat.Suppressed);
        Assert.InRange(a, 1e-6f, 0.5f);
        AssertFadesIn(chat, 1.01f, autoHide: false);
    }

    [Fact]
    public void Reset_ClearsSuppression()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        chat.Reset();
        Assert.False(chat.Suppressed);
        Assert.Equal(1f, chat.Alpha);
        Assert.Equal(1f, chat.Advance(Dt, false, true, 0f, true));
    }

    // ---------- Overloads without introActive ----------

    [Fact]
    public void OldOpened_LiftsSuppression_LikeOpenedFalse()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        chat.Opened();
        Assert.False(chat.Suppressed);
        Assert.Equal(0f, chat.Alpha);
        Assert.Equal(1f, Rising(chat, 0f, 16, intro: false));
    }

    [Fact]
    public void OldAdvance_OnSuppressed_ActsAsAfterIntro()
    {
        var chat = new UixChatFade();
        chat.Suppress();
        Assert.Equal(0f, chat.Advance(Dt, false, true, 1f));
        Assert.True(chat.Suppressed);
        chat.Advance(Dt, false, true, 0f); // activity
        Assert.False(chat.Suppressed);
    }

    [Fact]
    public void OldOverloads_MatchNewWithoutIntro_AndIntroIsIrrelevantUnlessSuppressed()
    {
        var oldApi = new UixChatFade();
        var newApi = new UixChatFade();
        var introOn = new UixChatFade(); // never suppressed: the intro flag must change nothing

        void Frame(float dt, bool focused, bool autoHide, float idle, string what)
        {
            float a = oldApi.Advance(dt, focused, autoHide, idle);
            float b = newApi.Advance(dt, focused, autoHide, idle, false);
            float c = introOn.Advance(dt, focused, autoHide, idle, true);
            Assert.True(a == b && a == c, $"{what}: old {a}, new {b}, intro {c}");
        }

        for (int c = 0; c <= 1600; c += 2)
        {
            Frame(Dt, false, true, c / 100f, $"timeout idle {c / 100f}");
        }
        oldApi.Opened();
        newApi.Opened(false);
        introOn.Opened(false);
        for (int c = 0; c <= 20; c++)
        {
            Frame(Dt, false, true, c / 100f, $"opened idle {c / 100f}");
        }
        Frame(Dt, true, true, 50f, "focused");
        Frame(Dt, false, false, 50f, "auto-hide off");
        Frame(float.NaN, false, true, float.NaN, "bad input");
        Assert.False(oldApi.Suppressed || newApi.Suppressed || introOn.Suppressed);
    }
}
