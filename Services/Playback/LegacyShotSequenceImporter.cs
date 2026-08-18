using CineCam.Models;
using CineCam.Models.Playback;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CineCam.Services.Playback
{
    public sealed class LegacyShotSequenceImporter
    {
        private const float DefaultTransitionDuration = 3.0f;
        private const float DefaultHoldDuration = 1.0f;

        public CineTimelineDocument ImportShots(
            string timelineName,
            IEnumerable<CameraShot> shots,
            float transitionDuration = DefaultTransitionDuration,
            float holdDuration = DefaultHoldDuration)
        {
            List<CameraShot> orderedShots = (shots ?? Enumerable.Empty<CameraShot>())
                .Where(shot => shot != null)
                .OrderBy(shot => shot.Name)
                .ToList();

            return BuildTimeline(
                string.IsNullOrWhiteSpace(timelineName) ? "Imported Shots" : timelineName,
                orderedShots,
                transitionDuration,
                holdDuration,
                "legacy-shots");
        }

        public CineTimelineDocument ImportSequence(CameraSequence sequence, IEnumerable<CameraShot> shots)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            Dictionary<string, CameraShot> shotsByName = (shots ?? Enumerable.Empty<CameraShot>())
                .Where(shot => shot != null && !string.IsNullOrWhiteSpace(shot.Name))
                .GroupBy(shot => shot.Name)
                .ToDictionary(group => group.Key, group => group.First());

            var missingShotNames = new List<string>();
            var orderedShots = new List<CameraShot>();

            foreach (string shotName in sequence.ShotNames ?? new List<string>())
            {
                if (string.IsNullOrWhiteSpace(shotName))
                {
                    continue;
                }

                if (shotsByName.TryGetValue(shotName, out CameraShot shot))
                {
                    orderedShots.Add(shot);
                }
                else
                {
                    missingShotNames.Add(shotName);
                }
            }

            CineTimelineDocument document = BuildTimeline(
                sequence.Name,
                orderedShots,
                sequence.DefaultTransitionDuration,
                sequence.DefaultHoldDuration,
                "legacy-sequence");

            document.Metadata["legacySequenceName"] = sequence.Name;
            if (missingShotNames.Count > 0)
            {
                document.Metadata["missingShotNames"] = string.Join(",", missingShotNames);
            }

            return document;
        }

        private static CineTimelineDocument BuildTimeline(
            string timelineName,
            IReadOnlyList<CameraShot> orderedShots,
            float transitionDuration,
            float holdDuration,
            string sourceKind)
        {
            var document = new CineTimelineDocument(timelineName);
            document.Metadata["source"] = sourceKind;
            document.Metadata["legacyImport"] = "true";

            TimelineTrack cameraTrack = document.GetPrimaryCameraTrack();
            cameraTrack.Clips.Clear();

            if (orderedShots.Count == 0)
            {
                document.Duration = 0f;
                return document;
            }

            float safeTransitionDuration = Math.Max(0f, transitionDuration);
            float safeHoldDuration = Math.Max(0f, holdDuration);
            float keyframeSpacing = safeTransitionDuration + safeHoldDuration;
            float timelineDuration = orderedShots.Count == 1
                ? safeHoldDuration
                : ((orderedShots.Count - 1) * keyframeSpacing) + safeHoldDuration;

            var clip = new TimelineClip("Imported Camera Path", 0f, timelineDuration)
            {
                Interpolation = InterpolationMode.SmoothStep
            };

            for (int i = 0; i < orderedShots.Count; i++)
            {
                CameraShot shot = orderedShots[i];
                float keyframeTime = i * keyframeSpacing;

                clip.CameraKeyframes.Add(new CameraKeyframe(
                    $"legacy-shot-{TimelineRepository.SanitizeFileName(shot.Name)}",
                    keyframeTime,
                    shot.Position,
                    shot.Rotation,
                    shot.FieldOfView)
                {
                    EntityBinding = EntityBinding.None
                });
            }

            cameraTrack.Clips.Add(clip);
            document.Duration = timelineDuration;
            return document;
        }
    }
}
