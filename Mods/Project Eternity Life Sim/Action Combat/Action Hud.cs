using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action fight on screen: the attacks the foes announce, what each blow does, the locked foe and the controls.
    public static class ActionHud
    {
        private const float HitRise = 54f;
        private const float HitDrift = 34f;
        private const float AnnounceLift = 62f;
        private const float NameLift = 22f;
        private const int LockSize = 15;
        private const int LockThickness = 3;

        private static readonly Color LockColor = new Color(255, 214, 120);
        private static readonly Color AnnounceColor = new Color(255, 70, 50);
        private static readonly Color DefenseColor = new Color(150, 205, 255);
        private static readonly Color HealingColor = new Color(120, 230, 130);
        private static readonly Color GlancingColor = new Color(190, 190, 190);

        public static void Draw(CustomSpriteBatch g, OverworldEncounter Encounter, Camera3D Camera, PlayerCharacter LockedTarget)
        {
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                ActionFighter Fighter = Encounter.Action.GetFighter(Combatant);
                if (ActionCombat.HasPlayer(Combatant))
                {
                    continue;
                }

                if (Fighter.IsReleasing())
                {
                    DrawAnnouncement(g, Camera, Combatant, Fighter.GetReleaseShare(), Fighter.GetReleaseName());
                }
                else if (Fighter.GetAnnouncedShare() > 0f)
                {
                    DrawAnnouncement(g, Camera, Combatant, Fighter.GetAnnouncedShare(), string.Empty);
                }
            }

            foreach (ActionHitText ShownHit in Encounter.Action.ListHitText)
            {
                DrawHit(g, Camera, ShownHit);
            }

            if (LockedTarget != null)
            {
                DrawLock(g, Camera, LockedTarget);
            }

            TextHelper.DrawText(g, "WASD move | Left click / LB attack | Hold right click / LT guard | Space / B dodge | Tab / R3 lock a foe | Shift sprint | 1-8 shortcuts | K choose them | P orders", new Vector2(40, 48), Color.LightGray);
        }

        // A mark over the head that grows until the blow starts, or until what is named leaves the hands. A foe's is red, a friend's blue.
        private static void DrawAnnouncement(CustomSpriteBatch g, Camera3D Camera, PlayerCharacter Combatant, float AnnouncedShare, string Name)
        {
            Vector3 Pixel = GetPixel(g, Camera, GetMarkPlace(Combatant));
            if (IsInView(Pixel))
            {
                Color MarkColor = Color.Lerp(LockColor, AnnounceColor, AnnouncedShare);
                if (Combatant.Combat.Side == SkirmishSide.Hero)
                {
                    MarkColor = DefenseColor;
                }
                else
                {
                    DrawScaledText(g, "!", new Vector2(Pixel.X, Pixel.Y - AnnounceLift), MarkColor, 3f + AnnouncedShare * 2f);
                }

                DrawScaledText(g, Name, new Vector2(Pixel.X, Pixel.Y - NameLift), MarkColor, 1.3f);
            }
        }

        private static void DrawHit(CustomSpriteBatch g, Camera3D Camera, ActionHitText ShownHit)
        {
            Vector3 Pixel = GetPixel(g, Camera, GetMarkPlace(ShownHit.Target));
            if (!IsInView(Pixel))
            {
                return;
            }

            float Progress = ShownHit.GetProgress();
            float Rise = 1f - (1f - Progress) * (1f - Progress);
            Vector2 Place = new Vector2(Pixel.X + HitDrift * ShownHit.SideShare * (.5f + Rise), Pixel.Y - HitRise * Rise);
            DrawScaledText(g, ShownHit.Text, Place, GetHitColor(ShownHit.Kind) * Math.Min(1f, (1f - Progress) * 3f), GetHitScale(ShownHit.Kind));
        }

        private static Color GetHitColor(ActionHitText.Kinds Kind)
        {
            switch (Kind)
            {
                case ActionHitText.Kinds.Critical:
                    return Color.Gold;

                case ActionHitText.Kinds.Glancing:
                    return GlancingColor;

                case ActionHitText.Kinds.Defense:
                    return DefenseColor;

                case ActionHitText.Kinds.Healing:
                    return HealingColor;

                default:
                    return Color.White;
            }
        }

        private static float GetHitScale(ActionHitText.Kinds Kind)
        {
            switch (Kind)
            {
                case ActionHitText.Kinds.Critical:
                    return 2.8f;

                case ActionHitText.Kinds.Glancing:
                    return 1.5f;

                case ActionHitText.Kinds.Defense:
                    return 1.7f;

                default:
                    return 2f;
            }
        }

        // Four corners around the chest of the foe.
        private static void DrawLock(CustomSpriteBatch g, Camera3D Camera, PlayerCharacter LockedTarget)
        {
            Vector3 Pixel = GetPixel(g, Camera, Vector3.Lerp(GetFeet(LockedTarget), GetMarkPlace(LockedTarget), .6f));
            if (!IsInView(Pixel))
            {
                return;
            }

            int CenterX = Convert.ToInt32(Pixel.X);
            int CenterY = Convert.ToInt32(Pixel.Y);
            for (int SideX = -1; SideX <= 1; SideX += 2)
            {
                for (int SideY = -1; SideY <= 1; SideY += 2)
                {
                    int CornerX = CenterX + SideX * LockSize;
                    int CornerY = CenterY + SideY * LockSize;
                    int Length = LockSize / 2;
                    g.Draw(GameScreen.sprPixel, new Rectangle(Math.Min(CornerX, CornerX - SideX * Length), CornerY - 1, Length, LockThickness), LockColor);
                    g.Draw(GameScreen.sprPixel, new Rectangle(CornerX - 1, Math.Min(CornerY, CornerY - SideY * Length), LockThickness, Length), LockColor);
                }
            }
        }

        // Over the middle of the body, as high as its head, which some creatures hold far in front of them.
        private static Vector3 GetMarkPlace(PlayerCharacter Combatant)
        {
            Vector3 Feet = GetFeet(Combatant);
            return new Vector3(Feet.X, HealthBars.GetHeadTop(Combatant).Y, Feet.Z);
        }

        private static Vector3 GetFeet(PlayerCharacter Combatant)
        {
            return Combatant.Rendering.GetDrawnWorld(ChunkOrigin.Shift(Combatant.SharedMapContex.CurrentMapInfo)).Translation;
        }

        // Where the point is in the pane, given in absolute space.
        private static Vector3 GetPixel(CustomSpriteBatch g, Camera3D Camera, Vector3 Point)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            Pane.X = 0;
            Pane.Y = 0;
            return Pane.Project(WorldAnchor.Render(Point), Camera.Projection, Camera.View, Matrix.Identity);
        }

        private static bool IsInView(Vector3 Pixel)
        {
            return Pixel.Z > 0f && Pixel.Z < 1f;
        }

        private static void DrawScaledText(CustomSpriteBatch g, string Text, Vector2 Center, Color TextColor, float Scale)
        {
            Vector2 HalfSize = TextHelper.fntShadowFont.MeasureString(Text) * .5f;
            g.DrawString(TextHelper.fntShadowFont, Text, Center, TextColor, 0f, HalfSize, Scale, SpriteEffects.None, 0f);
        }
    }
}
