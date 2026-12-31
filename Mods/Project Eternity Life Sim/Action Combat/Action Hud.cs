using System;
using System.Collections.Generic;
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
        private const float FlankedDrop = 30f;
        // A blow that comes from out of sight is announced on a ring this large around the middle of the pane, on the side it comes from.
        private const float RingShare = .38f;
        // What is this close to the edge of the pane is out of sight.
        private const float PaneMargin = 20f;
        // The mark over a head at the top of the pane stays at least this far from the edge.
        private const float MarkMargin = 34f;

        private static readonly Color LockColor = new Color(255, 214, 120);
        private static readonly Color AnnounceColor = new Color(255, 70, 50);
        private static readonly Color DefenseColor = new Color(150, 205, 255);
        private static readonly Color HealingColor = new Color(120, 230, 130);
        private static readonly Color GlancingColor = new Color(190, 190, 190);
        private static readonly Color FlankedColor = new Color(255, 140, 40);
        private const float BannerHeightShare = .2f;

        // LockedTarget: the foe the character of the player keeps its eyes on. Null without one.
        public static void Draw(CustomSpriteBatch g, OverworldEncounter Encounter, Camera3D Camera, PlayerCharacter Character, PlayerCharacter LockedTarget)
        {
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                ActionFighter Fighter = Encounter.Action.GetFighter(Combatant);
                if (ActionCombat.HasPlayer(Combatant))
                {
                    continue;
                }

                bool IsAgainstPlayer = Encounter.Action.GetBrain(Combatant).IsFighting(Character);
                if (Fighter.IsReleasing())
                {
                    DrawAnnouncement(g, Camera, Combatant, Fighter.GetReleaseShare(), Fighter.GetReleaseName(), IsAgainstPlayer);
                }
                else if (Fighter.GetAnnouncedShare() > 0f)
                {
                    DrawAnnouncement(g, Camera, Combatant, Fighter.GetAnnouncedShare(), string.Empty, IsAgainstPlayer);
                }
            }

            DrawReinforcements(g, Encounter, Camera, Character);
            foreach (ActionHitText ShownHit in Encounter.Action.ListHitText)
            {
                DrawHit(g, Camera, ShownHit);
            }

            if (LockedTarget != null)
            {
                DrawLock(g, Camera, LockedTarget, Encounter.Fight.IsFlanked(LockedTarget, Character));
            }

            TextHelper.DrawText(g, "WASD move | Left click / LB attack | Hold right click / LT guard | Space / B dodge | Tab / R3 lock a foe | Shift sprint | 1-8 / hold RB shortcuts | K / Back choose them | P orders", new Vector2(40, 48), Color.LightGray);
        }

        // Who just came into the fight and from which side, and the creature that runs to fetch others, for the player to stop it.
        private static void DrawReinforcements(CustomSpriteBatch g, OverworldEncounter Encounter, Camera3D Camera, PlayerCharacter Character)
        {
            PlayerCharacter Messenger = Encounter.Action.Reinforcements.GetMessenger();
            if (Messenger != null)
            {
                DrawSignAt(g, Camera, Messenger, "Fetching help!", FlankedColor, 1.5f);
            }

            foreach (PlayerCharacter Creature in Encounter.Fight.Bodies)
            {
                if (Creature.CurrentHP > 0 && Encounter.Action.Pursuit.IsRunningAway(Creature))
                {
                    DrawSignAt(g, Camera, Creature, "Running away!", DefenseColor, 1.5f);
                }
            }

            if (Encounter.Action.Reinforcements.IsMeetingAnnounced())
            {
                Viewport MeetingPane = g.GraphicsDevice.Viewport;
                DrawScaledText(g, "Another fight comes to yours!", new Vector2(MeetingPane.Width * .5f, MeetingPane.Height * BannerHeightShare), AnnounceColor, 2.4f);
                return;
            }

            List<PlayerCharacter> ListArrival = Encounter.Action.Reinforcements.GetAnnouncedArrivals();
            if (ListArrival.Count == 0)
            {
                DrawEscape(g, Encounter, Character);
                return;
            }

            string Banner = "Help is coming!";
            Color BannerColor = DefenseColor;
            if (Encounter.Fight.Relations.IsHostile(Character, ListArrival[0]))
            {
                Banner = "Reinforcements! " + ListArrival.Count + " more";
                BannerColor = AnnounceColor;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            DrawScaledText(g, Banner, new Vector2(Pane.Width * .5f, Pane.Height * BannerHeightShare), BannerColor, 2.4f);
            DrawSignAt(g, Camera, ListArrival[0], "+" + ListArrival.Count, BannerColor, 2.4f);
        }

        // How soon its foes lose the trail of the character.
        private static void DrawEscape(CustomSpriteBatch g, OverworldEncounter Encounter, PlayerCharacter Character)
        {
            double SecondsLeft = (1f - Encounter.Action.Pursuit.GetEscapeShare(Character)) * ActionPursuit.LostSeconds;
            // Nobody is after one on the ground, whose friends may still fight.
            if (Character.CurrentHP <= 0 || SecondsLeft >= ActionPursuit.LostSeconds || !Encounter.HasHostilePair())
            {
                return;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            DrawScaledText(g, "They are losing you... " + Convert.ToInt32(Math.Ceiling(SecondsLeft)), new Vector2(Pane.Width * .5f, Pane.Height * BannerHeightShare), DefenseColor, 1.8f);
        }

        // Over the head of the creature, or on the ring for one out of sight.
        public static void DrawSignAt(CustomSpriteBatch g, Camera3D Camera, PlayerCharacter Combatant, string Text, Color TextColor, float Scale)
        {
            Vector3 Pixel = GetPixel(g, Camera, GetMarkPlace(Combatant));
            Vector2 Place = new Vector2(Pixel.X, Math.Max(MarkMargin, Pixel.Y - NameLift));
            if (!IsInPane(g, Pixel))
            {
                Place = GetRingPlace(g, Camera, Combatant);
            }

            DrawScaledText(g, Text, Place, TextColor, Scale);
        }

        // A mark over the head that grows until the blow starts, or until what is named leaves the hands. A foe's is red, a friend's blue. The player also has to know of a blow
        // against it that it can't see.
        private static void DrawAnnouncement(CustomSpriteBatch g, Camera3D Camera, PlayerCharacter Combatant, float AnnouncedShare, string Name, bool IsAgainstPlayer)
        {
            Vector3 Pixel = GetPixel(g, Camera, GetMarkPlace(Combatant));
            if (IsAgainstPlayer && !IsInPane(g, Pixel))
            {
                DrawScaledText(g, "!", GetRingPlace(g, Camera, Combatant), Color.Lerp(LockColor, AnnounceColor, AnnouncedShare), 4f + AnnouncedShare * 3f);
                return;
            }

            if (IsInView(Pixel))
            {
                Color MarkColor = Color.Lerp(LockColor, AnnounceColor, AnnouncedShare);
                if (Combatant.Combat.Side == SkirmishSide.Hero)
                {
                    MarkColor = DefenseColor;
                }
                else
                {
                    DrawScaledText(g, "!", new Vector2(Pixel.X, Math.Max(MarkMargin, Pixel.Y - AnnounceLift)), MarkColor, 3f + AnnouncedShare * 2f);
                }

                DrawScaledText(g, Name, new Vector2(Pixel.X, Pixel.Y - NameLift), MarkColor, 1.3f);
            }
        }

        private static bool IsInPane(CustomSpriteBatch g, Vector3 Pixel)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            return IsInView(Pixel) && Pixel.X >= PaneMargin && Pixel.X <= Pane.Width - PaneMargin && Pixel.Y >= PaneMargin && Pixel.Y <= Pane.Height - PaneMargin;
        }

        // Up for what is ahead of the view, down for what is behind it.
        private static Vector2 GetRingPlace(CustomSpriteBatch g, Camera3D Camera, PlayerCharacter Combatant)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            Vector3 SeenPlace = Vector3.Transform(WorldAnchor.Render(GetMarkPlace(Combatant)), Camera.View);
            float Angle = MathF.Atan2(SeenPlace.X, -SeenPlace.Z);
            return new Vector2(Pane.Width * (.5f + MathF.Sin(Angle) * RingShare), Pane.Height * (.5f - MathF.Cos(Angle) * RingShare));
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

        // Four corners around the chest of the foe, of another color while it is caught between the player and an ally.
        private static void DrawLock(CustomSpriteBatch g, Camera3D Camera, PlayerCharacter LockedTarget, bool IsFlanked)
        {
            Vector3 Pixel = GetPixel(g, Camera, Vector3.Lerp(GetFeet(LockedTarget), GetMarkPlace(LockedTarget), .6f));
            if (!IsInView(Pixel))
            {
                return;
            }

            Color CornerColor = LockColor;
            if (IsFlanked)
            {
                CornerColor = FlankedColor;
                DrawScaledText(g, "Flanked", new Vector2(Pixel.X, Pixel.Y + FlankedDrop), FlankedColor, 1.2f);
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
                    g.Draw(GameScreen.sprPixel, new Rectangle(Math.Min(CornerX, CornerX - SideX * Length), CornerY - 1, Length, LockThickness), CornerColor);
                    g.Draw(GameScreen.sprPixel, new Rectangle(CornerX - 1, Math.Min(CornerY, CornerY - SideY * Length), LockThickness, Length), CornerColor);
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
