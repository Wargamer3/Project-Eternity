using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A KHR_audio_emitter emitter of the scenery and its sources. A positional emitter sounds from the node that holds it, at Location in the scene's space.
    /// A global emitter is listed on the scene and sounds everywhere, such as the scenery's music; its Location is the scene's origin.
    /// </summary>
    public sealed class SceneryAudioEmitter
    {
        public readonly string Name;
        public readonly bool IsPositional;
        public readonly Vector3 Location;
        public readonly List<SceneryAudioSource> ListSource;

        public SceneryAudioEmitter(string Name, bool IsPositional, Vector3 Location, List<SceneryAudioSource> ListSource)
        {
            this.Name = Name;
            this.IsPositional = IsPositional;
            this.Location = Location;
            this.ListSource = ListSource;
        }
    }
}
