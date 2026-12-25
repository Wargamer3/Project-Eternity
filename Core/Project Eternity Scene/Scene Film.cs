using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What makes the stage look like a film at one moment: its glow, its dark edges and its grain.
    /// </summary>
    public sealed class SceneFilm
    {
        public float Glow;
        public float GlowFrom;
        public float GlowSize;
        public Vector3 GlowTint;
        public float Vignette;
        public float VignetteSize;
        public float Grain;
        public float GrainSize;

        public bool ChangeNothing()
        {
            return Glow <= 0 && Vignette <= 0 && Grain <= 0;
        }

        /// <summary>
        /// Looks as a cue does.
        /// </summary>
        public void TakeLook(SceneFilmLook LookCue)
        {
            Glow = LookCue.Glow;
            GlowFrom = LookCue.GlowFrom;
            GlowSize = LookCue.GlowSize;
            GlowTint = CinematicScene.ReadVector(LookCue.GlowTint, Vector3.One);
            Vignette = LookCue.Vignette;
            VignetteSize = LookCue.VignetteSize;
            Grain = LookCue.Grain;
            GrainSize = LookCue.GrainSize;
        }

        /// <summary>
        /// Goes toward another look; a progress of 1 gives it exactly.
        /// </summary>
        public void BlendTo(SceneFilm NextFilm, float Progress)
        {
            // From or to a plain picture, only the strengths change: the sizes are those of the look there is.
            if (ChangeNothing())
            {
                BlendShapesTo(NextFilm, 1);
            }
            else if (!NextFilm.ChangeNothing())
            {
                BlendShapesTo(NextFilm, Progress);
            }

            Glow = MathHelper.LerpPrecise(Glow, NextFilm.Glow, Progress);
            Vignette = MathHelper.LerpPrecise(Vignette, NextFilm.Vignette, Progress);
            Grain = MathHelper.LerpPrecise(Grain, NextFilm.Grain, Progress);
        }

        private void BlendShapesTo(SceneFilm NextFilm, float Progress)
        {
            GlowFrom = MathHelper.LerpPrecise(GlowFrom, NextFilm.GlowFrom, Progress);
            GlowSize = MathHelper.LerpPrecise(GlowSize, NextFilm.GlowSize, Progress);
            GlowTint = Vector3.LerpPrecise(GlowTint, NextFilm.GlowTint, Progress);
            VignetteSize = MathHelper.LerpPrecise(VignetteSize, NextFilm.VignetteSize, Progress);
            GrainSize = MathHelper.LerpPrecise(GrainSize, NextFilm.GrainSize, Progress);
        }
    }
}
