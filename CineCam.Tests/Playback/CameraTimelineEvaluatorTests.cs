using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class CameraTimelineEvaluatorTests
    {
        public void EvaluatesExactKeyframe()
        {
            CineTimelineDocument document = CreateTwoKeyframeDocument(InterpolationMode.Linear);
            var evaluator = new CameraTimelineEvaluator();

            CameraTimelineSample sample = evaluator.Evaluate(document, 0f);

            AssertNotNull(sample, "Evaluator should return a sample.");
            AssertEqual(0f, sample.Position.X, "Exact keyframe should use first position.");
            AssertEqual(60f, sample.FieldOfView, "Exact keyframe should use first FOV.");
            AssertEqual("kf-a", sample.FromKeyframeId, "Sample should identify source keyframe.");
        }

        public void InterpolatesBetweenKeyframes()
        {
            CineTimelineDocument document = CreateTwoKeyframeDocument(InterpolationMode.Linear);
            var evaluator = new CameraTimelineEvaluator();

            CameraTimelineSample sample = evaluator.Evaluate(document, 5f);

            AssertEqual(5f, sample.Position.X, "Linear interpolation should evaluate midpoint position.");
            AssertEqual(45f, sample.FieldOfView, "Linear interpolation should evaluate midpoint FOV.");
            AssertEqual("kf-a", sample.FromKeyframeId, "Sample should identify source keyframe.");
            AssertEqual("kf-b", sample.ToKeyframeId, "Sample should identify target keyframe.");
        }

        public void HoldsWhenInterpolationModeIsHold()
        {
            CineTimelineDocument document = CreateTwoKeyframeDocument(InterpolationMode.Hold);
            var evaluator = new CameraTimelineEvaluator();

            CameraTimelineSample sample = evaluator.Evaluate(document, 5f);

            AssertEqual(0f, sample.Position.X, "Hold interpolation should keep source position.");
            AssertEqual(60f, sample.FieldOfView, "Hold interpolation should keep source FOV.");
        }

        public void ClampsBeforeFirstAndAfterLast()
        {
            CineTimelineDocument document = CreateTwoKeyframeDocument(InterpolationMode.Linear);
            var evaluator = new CameraTimelineEvaluator();

            CameraTimelineSample before = evaluator.Evaluate(document, -10f);
            CameraTimelineSample after = evaluator.Evaluate(document, 20f);

            AssertEqual(0f, before.Position.X, "Before first keyframe should clamp to first.");
            AssertEqual(10f, after.Position.X, "After last keyframe should clamp to last.");
        }

        public void EvaluatesSingleKeyframeTimeline()
        {
            var document = new CineTimelineDocument("Single");
            TimelineTrack track = document.GetPrimaryCameraTrack();
            var clip = new TimelineClip("Single Clip", 0f, 1f);
            clip.CameraKeyframes.Add(CreateKeyframe("only", 0f, 3f, 70f));
            track.Clips.Add(clip);

            CameraTimelineSample sample = new CameraTimelineEvaluator().Evaluate(document, 50f);

            AssertEqual(3f, sample.Position.X, "Single keyframe should evaluate for all times.");
            AssertEqual(70f, sample.FieldOfView, "Single keyframe FOV should evaluate for all times.");
        }

        public void CarriesEntityBindingAndOffsetsThroughSample()
        {
            var document = new CineTimelineDocument("Attached");
            TimelineTrack track = document.GetPrimaryCameraTrack();
            var clip = new TimelineClip("Attached Clip", 0f, 1f);
            CameraKeyframe keyframe = CreateKeyframe("attached", 0f, 2f, 55f);
            keyframe.EntityBinding = EntityBinding.LocalPlayer();
            keyframe.LocalPositionOffset = new Vector3JsonConverter(0f, 1f, 0f);
            keyframe.LocalRotationOffset = new QuaternionJsonConverter(0f, 0f, 0f, 1f);
            clip.CameraKeyframes.Add(keyframe);
            track.Clips.Add(clip);

            CameraTimelineSample sample = new CameraTimelineEvaluator().Evaluate(document, 0f);

            AssertEqual(EntityBindingKind.LocalPlayer, sample.EntityBinding.Kind, "Sample should carry entity binding.");
            AssertEqual(1f, sample.LocalPositionOffset.Y, "Sample should carry local position offset.");
        }

        public void EvaluatesRequestedCameraOutputRole()
        {
            var document = new CineTimelineDocument("Multi Camera");
            TimelineTrack mainTrack = document.GetCameraTrack(CameraOutputRole.Main);
            TimelineTrack previewTrack = document.GetCameraTrack(CameraOutputRole.Preview);

            var mainClip = new TimelineClip("Main Clip", 0f, 1f);
            mainClip.CameraKeyframes.Add(CreateKeyframe("main", 0f, 1f, 60f));
            mainTrack.Clips.Add(mainClip);

            var previewClip = new TimelineClip("Preview Clip", 0f, 1f);
            previewClip.CameraKeyframes.Add(CreateKeyframe("preview", 0f, 10f, 40f));
            previewTrack.Clips.Add(previewClip);

            var evaluator = new CameraTimelineEvaluator();
            CameraTimelineSample mainSample = evaluator.Evaluate(document, 0f, CameraOutputRole.Main);
            CameraTimelineSample previewSample = evaluator.Evaluate(document, 0f, CameraOutputRole.Preview);

            AssertEqual(1f, mainSample.Position.X, "Main role should read the main camera track.");
            AssertEqual(10f, previewSample.Position.X, "Preview role should read the preview camera track.");
            AssertEqual(40f, previewSample.FieldOfView, "Preview role should preserve its own FOV.");
        }

        private static CineTimelineDocument CreateTwoKeyframeDocument(InterpolationMode interpolation)
        {
            var document = new CineTimelineDocument("Two Keyframes");
            TimelineTrack track = document.GetPrimaryCameraTrack();
            var clip = new TimelineClip("Clip", 0f, 10f)
            {
                Interpolation = interpolation
            };
            clip.CameraKeyframes.Add(CreateKeyframe("kf-a", 0f, 0f, 60f));
            clip.CameraKeyframes.Add(CreateKeyframe("kf-b", 10f, 10f, 30f));
            track.Clips.Add(clip);
            document.Duration = 10f;
            return document;
        }

        private static CameraKeyframe CreateKeyframe(string id, float time, float x, float fieldOfView)
        {
            return new CameraKeyframe(
                id,
                time,
                new Vector3JsonConverter(x, 0f, 0f),
                new QuaternionJsonConverter(0f, 0f, 0f, 1f),
                fieldOfView);
        }

        private static void AssertNotNull(object value, string message)
        {
            if (value == null)
            {
                throw new InvalidOperationException(message);
            }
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
