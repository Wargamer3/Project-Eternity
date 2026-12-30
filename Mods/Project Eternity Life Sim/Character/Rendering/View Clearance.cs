using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lets the player see its character through a body larger than a person that comes between it and the view, as that of a companion that goes around a foe, and clears
    // anyone the view is about to go through.
    public static class ViewClearance
    {
        // What is left to see of a body that hides the character.
        private const float ClearedOpacity = .2f;
        // How far from the line of sight a body hides it, and how far it doesn't at all, in radii of the space it takes: its wings and its tail go past it.
        private const float HidingRadii = 1.3f;
        private const float ClearRadii = 2.1f;
        // The part of the way to the character past which a body hides less of it, and past which it stands beside it or behind it.
        private const float PassedShare = .7f;
        private const float BesideShare = .95f;
        // How far over a body the line of sight goes to be clear of it, in radii of its space.
        private const float ClearHeightRadii = .6f;
        // The view follows the character when it looks this close to it. The one of a scene, or a free one, looks elsewhere.
        private const float FollowingMeters = 2.5f;
        // How near the eye a person starts to clear, and how near nothing is left of it.
        private const float ClearingMeters = 1.4f;
        private const float GoneMeters = .8f;

        // 1 for a body that hides nothing.
        public static float GetBodyOpacity(PlayerCharacter Viewer, PlayerCharacter Creature, Camera3D Camera)
        {
            float Radius = Creature.CreatureSize.GetSpaceRadiusUnits();
            if (Viewer == null || Creature == Viewer || Viewer.SceneHold != null || Viewer.SharedMapContex == null)
            {
                return 1f;
            }

            Vector3 Eye = WorldAnchor.Render(Camera.CameraPosition3D);
            Vector3 Aim = WorldAnchor.Render(Camera.LookAtTarget);
            Vector3 Feet = GetFeet(Viewer);
            if (Vector2.Distance(new Vector2(Aim.X, Aim.Z), new Vector2(Feet.X, Feet.Z)) > FollowingMeters * PracticeMath.UnitsPerMeter)
            {
                return 1f;
            }

            Vector3 Body = GetFeet(Creature);
            float Height = CharacterAnimation.GetSizeHeight(Creature.CreatureSize.GetSize());
            if (Radius <= PracticeMath.ToUnits(2.5f))
            {
                return GetOpacityNearEye(Eye, Body, Height);
            }

            Vector2 Sight = new Vector2(Aim.X - Eye.X, Aim.Z - Eye.Z);
            Vector2 FromEye = new Vector2(Body.X - Eye.X, Body.Z - Eye.Z);
            float Share = MathHelper.Clamp(Vector2.Dot(FromEye, Sight) / Math.Max(1f, Sight.LengthSquared()), 0f, 1f);
            float Aside = Vector2.Distance(FromEye, Sight * Share) / Radius;
            float Over = (MathHelper.Lerp(Eye.Y, Aim.Y, Share) - Body.Y - Height) / Radius;
            float Clearance = Math.Max(GetShareBetween(HidingRadii, ClearRadii, Aside), GetShareBetween(PassedShare, BesideShare, Share));
            Clearance = Math.Max(Clearance, GetShareBetween(0f, ClearHeightRadii, Over));
            return MathHelper.Lerp(ClearedOpacity, 1f, Clearance);
        }

        private static float GetOpacityNearEye(Vector3 Eye, Vector3 Body, float Height)
        {
            // The closest point of the body stands at the height of the eye, or on the top of the head under it.
            Vector3 Closest = new Vector3(Body.X, MathHelper.Clamp(Eye.Y, Body.Y, Body.Y + Height), Body.Z);
            return GetShareBetween(GoneMeters, ClearingMeters, Vector3.Distance(Eye, Closest) / PracticeMath.UnitsPerMeter);
        }

        private static Vector3 GetFeet(PlayerCharacter Character)
        {
            return ChunkOrigin.ModelWorld(Character.Position, ChunkOrigin.Near(Character.SharedMapContex.CurrentMapInfo));
        }

        private static float GetShareBetween(float From, float To, float Value)
        {
            return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Value - From) / (To - From), 0f, 1f));
        }
    }
}
