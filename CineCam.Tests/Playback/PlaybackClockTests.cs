using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class PlaybackClockTests
    {
        public void PlayTickPauseAndStopAreDeterministic()
        {
            var clock = new PlaybackClock { Duration = 10f };

            clock.Play();
            clock.Tick(2f);
            AssertEqual(PlaybackState.Playing, clock.State, "Clock should be playing after Play.");
            AssertEqual(2f, clock.CurrentTime, "Clock should advance by delta seconds.");

            clock.Pause();
            clock.Tick(2f);
            AssertEqual(PlaybackState.Paused, clock.State, "Clock should pause.");
            AssertEqual(2f, clock.CurrentTime, "Paused clock should not advance.");

            clock.Stop();
            AssertEqual(PlaybackState.Stopped, clock.State, "Clock should stop.");
            AssertEqual(0f, clock.CurrentTime, "Stopped clock should reset time.");
        }

        public void ScrubClampsWhenLoopDisabled()
        {
            var clock = new PlaybackClock { Duration = 4f };

            clock.ScrubTo(8f);

            AssertEqual(PlaybackState.Scrubbing, clock.State, "Scrub should enter scrubbing state.");
            AssertEqual(4f, clock.CurrentTime, "Scrub should clamp to duration.");
        }

        public void TickWrapsWhenLoopEnabled()
        {
            var clock = new PlaybackClock { Duration = 5f, LoopEnabled = true };

            clock.Play();
            clock.Tick(6.5f);

            AssertEqual(PlaybackState.Playing, clock.State, "Looping playback should continue playing.");
            AssertEqual(1.5f, clock.CurrentTime, "Looping playback should wrap elapsed time.");
        }

        public void PlaybackSpeedScalesTickDelta()
        {
            var clock = new PlaybackClock { Duration = 10f, PlaybackSpeed = 2f };

            clock.Play();
            clock.Tick(1.25f);

            AssertEqual(2.5f, clock.CurrentTime, "Playback speed should scale delta seconds.");
        }

        public void NonLoopingPlaybackPausesAtEnd()
        {
            var clock = new PlaybackClock { Duration = 3f };

            clock.Play();
            clock.Tick(10f);

            AssertEqual(PlaybackState.Paused, clock.State, "Non-looping playback should pause at the end.");
            AssertEqual(3f, clock.CurrentTime, "Non-looping playback should clamp at duration.");
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException($"{message} Expected: {expected}. Actual: {actual}.");
            }
        }
    }
}
