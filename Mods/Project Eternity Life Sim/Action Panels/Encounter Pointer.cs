using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The hostile under the mouse in a fight: the ray of the mouse against an upright capsule around each body. Both are absolute, because the matrix of a drawn body
    /// is in the frame of the last pane that drew it, which can be the pane of another player.
    /// </summary>
    public static class EncounterPointer
    {
        const float PickRadius = PhysicsManager.CharacterRadius * 1.5f;
        const float PickHeight = PhysicsManager.CharacterLength * 1.1f;
        // How far right of the mouse and under it a line written beside it starts.
        const int TextOffset = 18;
        const int LineHeight = 22;
        const int LineWidth = 420;

        // The nearest living hostile of Attacker under the mouse in the pane of Owner, or null when the mouse points at none or is over another pane.
        public static PlayerCharacter GetPointedHostile(OverworldEncounter Encounter, PlayerCharacter Attacker, PlayerOverseer Owner)
        {
            if (Owner.Camera == null)
            {
                return null;
            }

            MouseState Now = Mouse.GetState();
            Viewport Pane = new Viewport(Owner.Pane);
            if (!MapCursor.TryScreenRay(Pane, Owner.Camera.View, Owner.Camera.Projection, new Vector2(Now.X, Now.Y), out Ray PointerRay, out float Distance))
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

                Vector3 Feet = ChunkOrigin.ModelWorld(Combatant.Position, ChunkOrigin.Shift(Combatant.SharedMapContex.CurrentMapInfo));
                float Along = GetDistanceAlongRay(PointerRay, Feet);
                if (Along >= 0f && Along < Nearest)
                {
                    Nearest = Along;
                    PointedHostile = Combatant;
                }
            }

            return PointedHostile;
        }

        // The mouse is read in the window, and the pane being drawn starts at its own corner.
        public static void DrawBesideMouse(CustomSpriteBatch g, string Text, Color TextColor)
        {
            MouseState Now = Mouse.GetState();
            Viewport Pane = g.GraphicsDevice.Viewport;
            TextHelper.DrawText(g, Text, new Vector2(Now.X - Pane.X + TextOffset, Now.Y - Pane.Y + TextOffset), TextColor);
        }

        // Under the line written beside the mouse.
        public static void DrawUnderMouseText(CustomSpriteBatch g, List<string> ListText, Color TextColor)
        {
            MouseState Now = Mouse.GetState();
            Viewport Pane = g.GraphicsDevice.Viewport;
            int LineTop = Now.Y - Pane.Y + TextOffset;
            foreach (string Text in ListText)
            {
                foreach (string TextLine in TextHelper.FitToWidth(TextHelper.fntShadowFont, Text, LineWidth))
                {
                    LineTop += LineHeight;
                    TextHelper.DrawText(g, TextLine, new Vector2(Now.X - Pane.X + TextOffset, LineTop), TextColor);
                }
            }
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
