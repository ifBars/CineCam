using CineCam.Models.Playback;
using System.Collections.Generic;
using System.Linq;

namespace CineCam.Services.Playback
{
    public static class TimelineMarkerBuilder
    {
        public static IReadOnlyList<TimelineMarkerSnapshot> Build(CineTimelineDocument document, CameraOutputRole role)
        {
            if (document == null)
            {
                return new List<TimelineMarkerSnapshot>();
            }

            var markers = new List<TimelineMarkerSnapshot>();
            foreach (TimelineTrack track in document.Tracks.Where(track => track.Enabled && track.Type == TimelineTrackType.Camera && track.CameraOutputRole == role))
            {
                foreach (TimelineClip clip in track.Clips)
                {
                    foreach (CameraKeyframe keyframe in clip.CameraKeyframes)
                    {
                        markers.Add(new TimelineMarkerSnapshot(
                            clip.StartTime + keyframe.Time,
                            TimelineMarkerKind.CameraKeyframe,
                            role,
                            "Key",
                            keyframe.EntityBinding));
                    }

                    if (clip.DollyPath == null)
                    {
                        continue;
                    }

                    foreach (DollyPathPoint point in clip.DollyPath.Points)
                    {
                        markers.Add(new TimelineMarkerSnapshot(
                            clip.StartTime + point.Time,
                            TimelineMarkerKind.DollyPoint,
                            role,
                            "Dolly",
                            point.EntityBinding));
                    }
                }
            }

            return markers
                .OrderBy(marker => marker.Time)
                .ThenBy(marker => marker.Kind)
                .ToList();
        }
    }
}
