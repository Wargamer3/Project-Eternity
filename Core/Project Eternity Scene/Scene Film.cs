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
        /// Goes toward the look of a cue; a progress of 1 gives it exactly.
        /// </summary>
        public void BlendTo(SceneFilmLook LookCue, float Progress)
        {
            if (ChangeNothing())
            {
                // Coming from a plain picture, only the strengths change: the sizes are those of the cue at once.
                TakeShapes(LookCue);
            }

            Glow = MathHelper.LerpPrecise(Glow, LookCue.Glow, Progress);
            GlowFrom = MathHelper.LerpPrecise(GlowFrom, LookCue.GlowFrom, Progress);
            GlowSize = MathHelper.LerpPrecise(GlowSize, LookCue.GlowSize, Progress);
            GlowTint = Vector3.LerpPrecise(GlowTint, CinematicScene.ReadVector(LookCue.GlowTint, Vector3.One), Progress);
            Vignette = MathHelper.LerpPrecise(Vignette, LookCue.Vignette, Progress);
            VignetteSize = MathHelper.LerpPrecise(VignetteSize, LookCue.VignetteSize, Progress);
            Grain = MathHelper.LerpPrecise(Grain, LookCue.Grain, Progress);
            GrainSize = MathHelper.LerpPrecise(GrainSize, LookCue.GrainSize, Progress);
        }

        private void TakeShapes(SceneFilmLook LookCue)
        {
            GlowFrom = LookCue.GlowFrom;
            GlowSize = LookCue.GlowSize;
            GlowTint = CinematicScene.ReadVector(LookCue.GlowTint, Vector3.One);
            VignetteSize = LookCue.VignetteSize;
            GrainSize = LookCue.GrainSize;
        }
    }
}
