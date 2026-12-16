using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BoardModelAnimation
    {
        public enum Clips { CreatureIdle, SpellReaction }

        internal readonly Animated3DModel Model;
        private double PoseSeconds;
        private double TextureSeconds;
        public Clips ActiveClip { get; private set; }

        internal BoardModelAnimation(Animated3DModel Model)
        {
            this.Model = Model;
            ActiveClip = Clips.CreatureIdle;
        }

        public void PlaySpellReaction()
        {
            ActiveClip = Clips.SpellReaction;
            Model.IsLooping = false;
            Model.PlayAnimation(0);
            Model.RestartAnimation();
            PoseSeconds = 0;
            TextureSeconds = 0;
        }

        public void SetAnimationSeconds(double Seconds)
        {
            ApplyPose();
            Model.SetAnimationSeconds(Seconds);
            PoseSeconds = Model.AnimationSeconds;
        }

        public void PlayCreatureIdle()
        {
            ApplyPose();
            SorcererStreetGltf.PlayCreatureIdle(Model);
            PoseSeconds = Model.AnimationSeconds;
            TextureSeconds = Model.TextureSeconds;
            ActiveClip = Clips.CreatureIdle;
        }

        public void Update(GameTime gameTime)
        {
            ApplyPose();
            Model.Update(gameTime);
            PoseSeconds = Model.AnimationSeconds;
            TextureSeconds = Model.TextureSeconds;
        }

        // The GPU model is shared. Restore this creature's two clocks before sampling or drawing it.
        internal void ApplyPose()
        {
            if (ActiveClip == Clips.CreatureIdle)
            {
                SorcererStreetGltf.PlayCreatureIdle(Model);
            }
            else
            {
                Model.IsLooping = false;
                Model.PlayAnimation(0);
            }

            if (Model.TextureSeconds != TextureSeconds)
            {
                Model.SetTextureSeconds(TextureSeconds);
            }
            if (Model.AnimationSeconds != PoseSeconds)
            {
                Model.SetAnimationSeconds(PoseSeconds);
            }
        }
    }
}
