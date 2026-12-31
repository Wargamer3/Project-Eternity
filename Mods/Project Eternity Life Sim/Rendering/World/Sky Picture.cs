using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One picture of the clouds over a place, and what the sky was like when it was begun.
    public sealed class SkyPicture
    {
        // The sky has jumped when it is this far from what it was in the last picture: a night slept through, or a journey in one step.
        const float FarthestStep = 60000f;
        const float FarthestDrift = 40000f;
        const float LargestCoverChange = 0.5f;
        const float LargestBaseChange = 32000f;
        const float LeastSunLikeness = 0.98f;

        public readonly RenderTarget2D Map;
        public Vector3 Eye;
        public Vector2 Drift;
        public Vector3 SunDirection;
        // Toward the sun, or at night toward the moon.
        public Vector3 LightDirection;
        public float Cover;
        public float CloudBase;
        // How far the puffs had risen through the clouds.
        public float Rise;

        public SkyPicture(GraphicsDevice Device, int Size)
        {
            Map = new RenderTarget2D(Device, Size, Size, false, SurfaceFormat.Rgba1010102, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }

        // What passes slowly, such as a cloud cover that changes along a walk, comes in with the next pictures instead.
        public bool HasSkyJumped(Vector3 EyeNow)
        {
            if (Vector3.Distance(Eye, EyeNow) > FarthestStep || Vector2.Distance(Drift, SkyDraw.CloudDrift) > FarthestDrift)
            {
                return true;
            }

            return Math.Abs(Cover - SkyDraw.Cover) > LargestCoverChange || Math.Abs(CloudBase - SkyDraw.CloudBase) > LargestBaseChange
                || Vector3.Dot(SunDirection, SkyDraw.SunDirection) < LeastSunLikeness;
        }

        // From this picture's eye to one of now, as the clouds saw it pass.
        public Vector3 GetShift(Vector3 EyeNow, Vector2 DriftNow)
        {
            return EyeNow - Eye - new Vector3(DriftNow.X - Drift.X, 0f, DriftNow.Y - Drift.Y);
        }
    }
}
