using System.Collections.Generic;
using Newtonsoft.Json;

namespace CineCam.Models.Playback
{
    public sealed class DollyPath
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DollyPathMode Mode { get; set; }
        public bool LoopEnabled { get; set; }
        public List<DollyPathPoint> Points { get; set; }

        [JsonConstructor]
        public DollyPath(
            string id,
            string name,
            DollyPathMode mode = DollyPathMode.CatmullRom,
            bool loopEnabled = false,
            List<DollyPathPoint> points = null)
        {
            Id = string.IsNullOrWhiteSpace(id) ? TimelineId.New("dolly-path") : id;
            Name = string.IsNullOrWhiteSpace(name) ? "Dolly Path" : name;
            Mode = mode;
            LoopEnabled = loopEnabled;
            Points = points ?? new List<DollyPathPoint>();
        }

        public DollyPath(string name = "Dolly Path")
            : this(TimelineId.New("dolly-path"), name)
        {
        }
    }
}
