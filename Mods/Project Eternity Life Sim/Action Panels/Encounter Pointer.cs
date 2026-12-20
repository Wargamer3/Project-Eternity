using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The hostile under the mouse in a fight: the ray of the mouse against an upright capsule around each body, where it was last drawn.
    /// The ray is absolute and the drawn body matrix is in the render frame, so the body is moved back to absolute.
    /// </summary>
    public static class EncounterPointer
    {
        const float PickRadius = PhysicsManager.CharacterRadius * 1.5f;
        const float PickHeight = PhysicsManager.CharacterLength * 1.1f;

        // The nearest living hostile of Attacker under the mouse, or null when the mouse points at none.
        public static PlayerCharacter GetPointedHostile(OverworldEncounter Encounter, PlayerCharacter Attacker, Camera3D Camera)
        {
            if (Camera == null || GameScreen.GraphicsDevice == null)
            {
                return null;
            }

            MouseState Now = Mouse.GetState();
            if (!MapCursor.TryScreenRay(GameScreen.GraphicsDevice.Viewport, Camera.View, Camera.Projection, new Vector2(Now.X, Now.Y), out Ray PointerRay, out float Distance))
            {
                return null;
            }

            PlayerCharacter PointedHostile = null;
            float Nearest = Distance;
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant == null || Combatant.CurrentHP <= 0 || Combatant.Combat.HiddenFromBattle || !Encounter.Fight.Relations.IsHostile(Attacker, Combatant)
                    || !EncounterAwareness.CanTarget(Encounter.Fight, Attacker, Combatant))
                {
                    continue;
                }

                float Along = GetDistanceAlongRay(PointerRay, WorldAnchor.Absolute(Combatant.WorldMatrix.Translation));
                if (Along >= 0f && Along < Nearest)
                {
                    Nearest = Along;
                    PointedHostile = Combatant;
                }
            }

            return PointedHostile;
        }

        // How far along the ray it passes within PickRadius of the upright segment above Feet, or -1 when it misses.
        static float GetDistanceAlongRay(Ray PointerRay, Vector3 Feet)
        {
            Vector3 Offset = PointerRay.Position - Feet;
            float RayUp = PointerRay.Direction.Y;
            float RayOffset = Vector3.Dot(PointerRay.Direction, Offset);
            float Denominator = 1f - RayUp * RayUp;
            float Height;
            if (Denominator <= 0.0001f)
            {
                Height = 0f;
            }
            else
            {
                Height = (Offset.Y - RayUp * RayOffset) / Denominator;
            }

            Height = MathHelper.Clamp(Height, 0f, PickHeight);
            float Along = MathF.Max(0f, RayUp * Height - RayOffset);
            Vector3 OnRay = PointerRay.Position + PointerRay.Direction * Along;
            Vector3 OnBody = Feet + new Vector3(0f, Height, 0f);
            if (Vector3.Distance(OnRay, OnBody) > PickRadius)
            {
                return -1f;
            }

            return Along;
        }
    }
}
