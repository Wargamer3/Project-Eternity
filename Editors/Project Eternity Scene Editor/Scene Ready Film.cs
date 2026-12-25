using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A film look to start from.
    /// </summary>
    public sealed class SceneReadyFilm
    {
        public readonly string Name;
        public readonly SceneFilmLook Look;

        private SceneReadyFilm(string Name)
        {
            this.Name = Name;
            Look = new SceneFilmLook();
        }

        /// <summary>
        /// The first one suits most scenes.
        /// </summary>
        public static List<SceneReadyFilm> GetAll()
        {
            List<SceneReadyFilm> ListReadyFilm = new List<SceneReadyFilm>();
            AddFilm(ListReadyFilm, "Cinema", 0.35f, 0.62f, 0.55f, "1, 1, 1", 0.38f, 0.12f, 1.5f);
            AddFilm(ListReadyFilm, "Night lights", 0.8f, 0.42f, 0.65f, "1, 1, 1", 0.5f, 0.16f, 1.5f);
            AddFilm(ListReadyFilm, "Dream", 0.85f, 0.25f, 0.8f, "1, 0.93, 0.85", 0.22f, 0.05f, 1.5f);
            AddFilm(ListReadyFilm, "Old film", 0.3f, 0.5f, 0.45f, "1, 0.95, 0.85", 0.75f, 0.6f, 2.4f);
            AddFilm(ListReadyFilm, "Harsh", 0f, 0.6f, 0.5f, "1, 1, 1", 0.55f, 0.35f, 1.8f);
            return ListReadyFilm;
        }

        private static void AddFilm(List<SceneReadyFilm> ListReadyFilm, string Name, float Glow, float GlowFrom, float GlowSize, string GlowTint, float Vignette, float Grain, float GrainSize)
        {
            SceneReadyFilm ReadyFilm = new SceneReadyFilm(Name);
            ReadyFilm.Look.Glow = Glow;
            ReadyFilm.Look.GlowFrom = GlowFrom;
            ReadyFilm.Look.GlowSize = GlowSize;
            ReadyFilm.Look.GlowTint = GlowTint;
            ReadyFilm.Look.Vignette = Vignette;
            ReadyFilm.Look.Grain = Grain;
            ReadyFilm.Look.GrainSize = GrainSize;
            ListReadyFilm.Add(ReadyFilm);
        }
    }
}
