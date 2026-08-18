using CineCam.Tests.Playback;

var tests = new TimelineRepositoryTests();
tests.SaveLoadListDeleteRoundTrip();
tests.SanitizesInvalidFileNameCharacters();

var importerTests = new LegacyShotSequenceImporterTests();
importerTests.ImportsShotsAsSingleCameraTrack();
importerTests.ImportsSequenceInDeclaredShotOrderAndRecordsMissingShots();

var playbackClockTests = new PlaybackClockTests();
playbackClockTests.PlayTickPauseAndStopAreDeterministic();
playbackClockTests.ScrubClampsWhenLoopDisabled();
playbackClockTests.TickWrapsWhenLoopEnabled();
playbackClockTests.PlaybackSpeedScalesTickDelta();
playbackClockTests.NonLoopingPlaybackPausesAtEnd();

var cameraTimelineEvaluatorTests = new CameraTimelineEvaluatorTests();
cameraTimelineEvaluatorTests.EvaluatesExactKeyframe();
cameraTimelineEvaluatorTests.InterpolatesBetweenKeyframes();
cameraTimelineEvaluatorTests.HoldsWhenInterpolationModeIsHold();
cameraTimelineEvaluatorTests.ClampsBeforeFirstAndAfterLast();
cameraTimelineEvaluatorTests.EvaluatesSingleKeyframeTimeline();
cameraTimelineEvaluatorTests.CarriesEntityBindingAndOffsetsThroughSample();
cameraTimelineEvaluatorTests.EvaluatesRequestedCameraOutputRole();

var dollyPathEvaluatorTests = new DollyPathEvaluatorTests();
dollyPathEvaluatorTests.LinearPathSamplesBetweenPoints();
dollyPathEvaluatorTests.CatmullRomPathPassesThroughControlPoints();
dollyPathEvaluatorTests.CameraTimelineEvaluatorPrefersClipDollyPath();

var manualTimelineAuthoringTests = new ManualTimelineAuthoringTests();
manualTimelineAuthoringTests.AppendsSavedShotsAfterExistingKeyframes();
manualTimelineAuthoringTests.AppendsSavedShotsToDollyPath();
manualTimelineAuthoringTests.HonorsExplicitInsertionTime();

var timelineMarkerBuilderTests = new TimelineMarkerBuilderTests();
timelineMarkerBuilderTests.BuildsOrderedCameraAndDollyMarkersForActiveRole();
timelineMarkerBuilderTests.ReturnsEmptyMarkersForMissingDocument();
timelineMarkerBuilderTests.MarksAttachedKeyframesAndDollyPoints();

var timelineMarkerEditorTests = new TimelineMarkerEditorTests();
timelineMarkerEditorTests.DeletesNearestCameraKeyframeAndShrinksDuration();
timelineMarkerEditorTests.DeletesNearestDollyPoint();
timelineMarkerEditorTests.IgnoresMarkersOutsideRequestedRole();

Console.WriteLine("CineCam.Tests passed.");
