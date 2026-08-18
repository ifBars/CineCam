using CineCam.Models.Playback;
using System;

namespace CineCam.Services.Playback
{
    public sealed class PlaybackClock
    {
        private float duration;
        private float currentTime;
        private float playbackSpeed = 1f;

        public PlaybackState State { get; private set; } = PlaybackState.Stopped;

        public float Duration
        {
            get => duration;
            set
            {
                duration = Math.Max(0f, value);
                currentTime = ClampOrWrap(currentTime);
            }
        }

        public float CurrentTime => currentTime;

        public float PlaybackSpeed
        {
            get => playbackSpeed;
            set => playbackSpeed = Math.Max(0.01f, value);
        }

        public bool LoopEnabled { get; set; }

        public void Play()
        {
            if (duration <= 0f)
            {
                currentTime = 0f;
            }
            else if (!LoopEnabled && currentTime >= duration)
            {
                currentTime = 0f;
            }

            State = PlaybackState.Playing;
        }

        public void Pause()
        {
            if (State == PlaybackState.Playing || State == PlaybackState.Scrubbing)
            {
                State = PlaybackState.Paused;
            }
        }

        public void Stop()
        {
            currentTime = 0f;
            State = PlaybackState.Stopped;
        }

        public void ScrubTo(float time)
        {
            currentTime = ClampOrWrap(time);
            State = PlaybackState.Scrubbing;
        }

        public void Tick(float deltaSeconds)
        {
            if (State != PlaybackState.Playing)
            {
                return;
            }

            currentTime = ClampOrWrap(currentTime + (Math.Max(0f, deltaSeconds) * playbackSpeed));

            if (!LoopEnabled && currentTime >= duration)
            {
                State = PlaybackState.Paused;
            }
        }

        private float ClampOrWrap(float time)
        {
            if (duration <= 0f)
            {
                return 0f;
            }

            if (!LoopEnabled)
            {
                return Math.Min(duration, Math.Max(0f, time));
            }

            if (time < 0f)
            {
                float wrappedNegativeTime = duration - (Math.Abs(time) % duration);
                return wrappedNegativeTime >= duration ? 0f : wrappedNegativeTime;
            }

            return time % duration;
        }
    }
}
