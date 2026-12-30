using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hit points on screen: the controlled character's bar at the bottom left, and in an encounter a bar above each combatant's head
    // and the combatants in turn order stacked above the controlled character's bar.
    public static class HealthBars
    {
        const int Margin = 18;
        const int MainBarWidth = 300;
        const int MainBarHeight = 24;
        const int RosterBarWidth = 120;
        const int RosterRowHeight = 26;
        const int RosterTextWidth = 280;
        const int RosterGap = 10;
        const int RosterPadding = 4;
        // The roster never rises above this line of the pane, so the turn menu keeps room for its fixed lines and a few others.
        const int HighestRosterTop = 276;
        public const int ControlledBarRight = Margin + MainBarWidth;
        public const int RosterRight = Margin + RosterBarWidth + RosterTextWidth + 14;
        const int HeadBarWidth = 64;
        const int HeadBarHeight = 7;
        const int HeadBarLift = 6;
        const int LeaderMarkSize = 10;
        // Space left between the top of the head and the bar, in world units.
        const float HeadMargin = 4f;

        static readonly Color Track = new Color(18, 22, 36, 230);
        static readonly Color Edge = new Color(168, 186, 220, 230);
        static readonly Color Healthy = new Color(42, 186, 58);
        static readonly Color Hurt = new Color(214, 170, 40);
        static readonly Color Critical = new Color(196, 38, 42);
        static readonly Color Temporary = new Color(90, 160, 230);
        static readonly Color RosterBackground = new Color(0, 0, 0, 150);

        // The controlled character's bar with its name and hit points written on it.
        public static void DrawControlled(CustomSpriteBatch g, PlayerCharacter Controlled)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            Rectangle Bar = new Rectangle(Margin, GetControlledBarTop(Pane.Height), MainBarWidth, MainBarHeight);
            DrawBar(g, Bar, Controlled);
            TextHelper.DrawText(g, Controlled.Name + "  " + GetHitPointText(Controlled), new Vector2(Bar.X + 6, Bar.Y + 1), Color.White);
        }

        // The top of the roster in a pane, where the turn menu must end.
        public static int GetRosterTop(int PaneHeight, OverworldEncounter Encounter)
        {
            return GetFirstRowTop(PaneHeight, GetRosterCombatants(Encounter.Fight, Encounter.Fight.Acting, PaneHeight).Count) - RosterPadding;
        }

        static int GetFirstRowTop(int PaneHeight, int RowCount)
        {
            return GetControlledBarTop(PaneHeight) - RosterGap - RowCount * RosterRowHeight;
        }

        // The combatants the pane has room for. When some are left out, the rows follow the one shown in gold.
        static List<PlayerCharacter> GetRosterCombatants(Skirmish Fight, PlayerCharacter GoldCombatant, int PaneHeight)
        {
            List<PlayerCharacter> ListShownCombatant = GetShownCombatants(Fight);
            int RoomForRows = GetControlledBarTop(PaneHeight) - RosterGap - RosterPadding - HighestRosterTop;
            int RowCount = Math.Min(ListShownCombatant.Count, RoomForRows / RosterRowHeight);
            int FirstShownCombatant = Math.Max(0, Math.Min(ListShownCombatant.IndexOf(GoldCombatant) - RowCount / 2, ListShownCombatant.Count - RowCount));
            return ListShownCombatant.GetRange(FirstShownCombatant, RowCount);
        }

        // The combatants in turn order, and those out of the fight in gray. Without turns, the one its player drives is in gold instead of the one acting.
        public static void DrawRoster(CustomSpriteBatch g, OverworldEncounter Encounter, PlayerCharacter DrivenCharacter)
        {
            PlayerCharacter GoldCombatant = Encounter.Fight.Acting;
            if (Encounter.RealTime)
            {
                GoldCombatant = DrivenCharacter;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            List<PlayerCharacter> ListShownCombatant = GetRosterCombatants(Encounter.Fight, GoldCombatant, Pane.Height);
            int Top = GetFirstRowTop(Pane.Height, ListShownCombatant.Count);
            int BackgroundLeft = Margin - 6;
            int BackgroundHeight = ListShownCombatant.Count * RosterRowHeight + RosterPadding * 2;
            g.Draw(GameScreen.sprPixel, new Rectangle(BackgroundLeft, Top - RosterPadding, RosterRight - BackgroundLeft, BackgroundHeight), RosterBackground);
            for (int C = 0; C < ListShownCombatant.Count; C++)
            {
                PlayerCharacter Combatant = ListShownCombatant[C];
                int RowTop = Top + C * RosterRowHeight;
                Color NameColor = Color.White;
                if (Combatant == GoldCombatant && !Combatant.Combat.Incapacitated)
                {
                    NameColor = Color.Gold;
                }
                else if (Combatant.Combat.Incapacitated)
                {
                    NameColor = Color.Gray;
                }
                else if (Combatant.Combat.Side != SkirmishSide.Hero)
                {
                    NameColor = new Color(255, 170, 150);
                }

                DrawBar(g, new Rectangle(Margin, RowTop + 6, RosterBarWidth, RosterRowHeight - 12), Combatant);
                string RowText = Encounter.GetTurnName(Combatant) + "  " + GetHitPointText(Combatant);
                string ShownOrder = ActionOrders.GetShownOrder(Combatant);
                if (Encounter.RealTime && Combatant != GoldCombatant && Combatant.CurrentHP > 0 && ShownOrder.Length > 0)
                {
                    RowText += "  " + ShownOrder;
                }

                if (Encounter.RealTime && Encounter.Action.Morale.IsLeader(Combatant))
                {
                    DrawLeaderMark(g, new Vector2(Margin, RowTop + RosterRowHeight / 2f));
                }

                TextHelper.DrawText(g, RowText, new Vector2(Margin + RosterBarWidth + 8, RowTop + 1), NameColor);
            }
        }

        // The combatants in turn order, each master followed by its minions, which act in its turn and have none of their own.
        static List<PlayerCharacter> GetShownCombatants(Skirmish Fight)
        {
            List<PlayerCharacter> ListShownCombatant = new List<PlayerCharacter>();
            foreach (PlayerCharacter TurnCombatant in Fight.Order)
            {
                ListShownCombatant.Add(TurnCombatant);
                foreach (PlayerCharacter Minion in Fight.Bodies)
                {
                    if (Minion.Combat.Owner == TurnCombatant)
                    {
                        ListShownCombatant.Add(Minion);
                    }
                }
            }

            return ListShownCombatant;
        }

        // A small bar above the head of each combatant in sight. The pixels are relative to the viewport the batch draws in. Focus is the camera's look-at point.
        public static void DrawAboveHeads(CustomSpriteBatch g, OverworldEncounter Encounter, Matrix View, Matrix Projection, Vector3 Focus)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            Pane.X = 0;
            Pane.Y = 0;
            foreach (PlayerCharacter ShownCombatant in GetShownCombatants(Encounter.Fight))
            {
                if (ShownCombatant.Combat.HiddenFromBattle || ShownCombatant.Combat.Dead)
                {
                    continue;
                }

                Vector3 Head = GetHeadTop(ShownCombatant);
                if (Vector3.Distance(Head, Focus) > SpeechBubbles.DrawReach)
                {
                    continue;
                }

                Vector3 Pixel = Pane.Project(WorldAnchor.Render(Head), Projection, View, Matrix.Identity);
                if (Pixel.Z <= 0f || Pixel.Z >= 1f)
                {
                    continue;
                }

                Rectangle Bar = new Rectangle(Convert.ToInt32(Pixel.X) - HeadBarWidth / 2, Convert.ToInt32(Pixel.Y) - HeadBarLift - HeadBarHeight, HeadBarWidth, HeadBarHeight);
                DrawBar(g, Bar, ShownCombatant);
                if (Encounter.RealTime && Encounter.Action.Morale.IsLeader(ShownCombatant))
                {
                    DrawLeaderMark(g, new Vector2(Bar.X - LeaderMarkSize, Bar.Y + HeadBarHeight / 2f));
                }
            }
        }

        // A gold lozenge at the start of the bar of one that leads its group.
        static void DrawLeaderMark(CustomSpriteBatch g, Vector2 Center)
        {
            Vector2 HalfPixel = new Vector2(GameScreen.sprPixel.Width / 2f, GameScreen.sprPixel.Height / 2f);
            Vector2 PixelsPerTexel = new Vector2(1f / GameScreen.sprPixel.Width, 1f / GameScreen.sprPixel.Height);
            g.Draw(GameScreen.sprPixel, Center, null, Track, MathHelper.PiOver4, HalfPixel, PixelsPerTexel * (LeaderMarkSize + 4), SpriteEffects.None, 0f);
            g.Draw(GameScreen.sprPixel, Center, null, Color.Gold, MathHelper.PiOver4, HalfPixel, PixelsPerTexel * LeaderMarkSize, SpriteEffects.None, 0f);
        }

        // The absolute top of the head, from the head bones of the skeleton, so short creatures keep their bar on screen.
        // The matrix kept by a drawn body is in the frame of the last pane that drew it, which can be the pane of another player.
        public static Vector3 GetHeadTop(PlayerCharacter Combatant)
        {
            Matrix BodyWorld = Combatant.Rendering.GetDrawnWorld(ChunkOrigin.Shift(Combatant.SharedMapContex.CurrentMapInfo));
            Vector3 Feet = BodyWorld.Translation;
            if (Combatant.Animation.BodyModel == null)
            {
                return Feet + new Vector3(0f, SpeechBubbles.HeadClearance, 0f);
            }

            NodeInstance HeadBone = null;
            foreach (NodeInstance ActiveNode in Combatant.Animation.BodyModel.Armature.LogicalNodes)
            {
                if (IsBone(ActiveNode, "HeadTop_End"))
                {
                    HeadBone = ActiveNode;
                    break;
                }
                if (HeadBone == null && IsBone(ActiveNode, "Head"))
                {
                    HeadBone = ActiveNode;
                }
            }
            if (HeadBone == null)
            {
                return Feet + new Vector3(0f, SpeechBubbles.HeadClearance, 0f);
            }

            System.Numerics.Vector3 BonePosition = HeadBone.ModelMatrix.Translation;
            Vector3 Top = Vector3.Transform(new Vector3(BonePosition.X, BonePosition.Y, BonePosition.Z), BodyWorld);
            Top.Y += HeadMargin;
            return Top;
        }

        static bool IsBone(NodeInstance Node, string BoneName)
        {
            return Node.Name == BoneName || (Node.Name != null && Node.Name.EndsWith(":" + BoneName, System.StringComparison.Ordinal));
        }

        public static int GetControlledBarTop(int PaneHeight)
        {
            return PaneHeight - Margin - MainBarHeight;
        }

        // Green above half, yellow above a quarter, red below, with temporary hit points as a blue strip along the top.
        static void DrawBar(CustomSpriteBatch g, Rectangle Bar, PlayerCharacter Who)
        {
            g.Draw(GameScreen.sprPixel, new Rectangle(Bar.X - 1, Bar.Y - 1, Bar.Width + 2, Bar.Height + 2), Edge);
            g.Draw(GameScreen.sprPixel, Bar, Track);
            if (Who.MaxHP <= 0)
            {
                return;
            }

            float Share = MathHelper.Clamp(Convert.ToSingle(Who.CurrentHP) / Who.MaxHP, 0f, 1f);
            Color Fill = Critical;
            if (Share > 0.5f)
            {
                Fill = Healthy;
            }
            else if (Share > 0.25f)
            {
                Fill = Hurt;
            }

            g.Draw(GameScreen.sprPixel, new Rectangle(Bar.X, Bar.Y, Convert.ToInt32(Bar.Width * Share), Bar.Height), Fill);
            if (Who.BonusHP > 0)
            {
                float TemporaryShare = MathHelper.Clamp(Convert.ToSingle(Who.BonusHP) / Who.MaxHP, 0f, 1f);
                g.Draw(GameScreen.sprPixel, new Rectangle(Bar.X, Bar.Y, Convert.ToInt32(Bar.Width * TemporaryShare), Math.Max(2, Bar.Height / 4)), Temporary);
            }
        }

        static string GetHitPointText(PlayerCharacter Who)
        {
            if (Who.Combat.Dead)
            {
                return "dead";
            }

            string Text = Who.CurrentHP + "/" + Who.MaxHP + " HP";
            if (Who.BonusHP > 0)
            {
                Text += " +" + Who.BonusHP + " temp";
            }
            if (Who.Combat.Dying)
            {
                Text += ", dying " + Who.Combat.DyingValue;
            }
            if (Who.Disguise.IsWorn)
            {
                Text += ", in disguise";
            }

            return Text;
        }
    }
}
