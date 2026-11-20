using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonCombatPresentation
    {
        public static PlayerCharacter AimTarget(DungeonCharacterMind Mind, Camera3D Camera, IEnumerable<PlayerCharacter> Candidates, bool EnemiesOnly = false)
        {
            if (Mind == null || Camera == null)
            {
                return null;
            }
        
            Matrix ViewProjection = Camera.View * Camera.Projection;
            PlayerCharacter Best = null;
            float BestDistance = float.MaxValue;
            foreach (PlayerCharacter ActiveTarget in Candidates)
            {
                if (ActiveTarget == null || ActiveTarget == Mind.Owner || !Mind.Observable(ActiveTarget))
                {
                    continue;
                }
        
                bool EnemiesOnlyCondition = EnemiesOnly;

                if (EnemiesOnlyCondition)
                {
                    DungeonCharacterMind DungeonMind2 = ActiveTarget.DungeonMind;
                    DungeonPersonKind? Kind2 = null;
                    if (DungeonMind2 != null)
                    {
                        DungeonSpawn Spawn2 = DungeonMind2.Spawn;
                        DungeonPersonKind? Kind3 = null;
                        if (Spawn2 != null)
                        {
                            Kind3 = Spawn2.Kind;
                        }
                
                        Kind2 = Kind3;
                    }
                
                    EnemiesOnlyCondition = (Kind2 != DungeonPersonKind.Monster || ActiveTarget.CurrentHP <= 0 || ActiveTarget.Combat.Incapacitated);
                }

                if (EnemiesOnlyCondition)
                {
                    continue;
                }
        
                Vector3 At = ActiveTarget.Position;
                Vector4 Clip = Vector4.Transform(new Vector4(At.X, At.Z + 24f, At.Y, 1f), ViewProjection);
                if (Clip.W <= 0f || Clip.Z < 0f || Clip.Z > Clip.W || Math.Abs(Clip.X) > Clip.W || Math.Abs(Clip.Y) > Clip.W)
                {
                    continue;
                }
        
                float Aspect = Math.Abs(Camera.Projection.M22 / Camera.Projection.M11);
                float Distance = new Vector2(Clip.X / Clip.W * Aspect, Clip.Y / Clip.W).LengthSquared();
                if (Distance < BestDistance)
                {
                    Best = ActiveTarget;
                    BestDistance = Distance;
                }
            }
        
            return Best;
        }

        public static PlayerCharacter AimEnemy(DungeonCharacterMind Mind, Camera3D Camera)
        {
            return AimTarget(Mind, Camera, Mind.Owner.AI.Belief.ListVisibleCharacter, true);
        }

        public static bool QuickCast(DungeonCharacterMind Mind, SpellCard Card, Camera3D Camera, out string Feedback)
        {
            List<PlayerCharacter> ListTargets = Mind.SpellTargets(Card);
            PlayerCharacter Target;
            if (ListTargets.Contains(Mind.Owner))
            {
                Target = Mind.Owner;
            }
            else if (ListTargets.Contains(null))
            {
                Target = null;
            }
            else
            {
                Target = AimTarget(Mind, Camera, ListTargets);
            }
        
        
            if (Target == null && !ListTargets.Contains(null))
            {
                Mind.CanBeginSpell(null, Card, out Feedback);
                if (Feedback.StartsWith("Invalid dungeon spell target", StringComparison.Ordinal))
                {
                    Feedback = "No valid visible target in the camera's view.";
                }
        
                Mind.Owner.Logs.AddLog(Feedback);
                return false;
            }
        
            bool Started = Mind.BeginSpell(Target, Card);
            Feedback = Mind.SpellStatus;
            return Started;
        }

        public static void DrawTarget(CustomSpriteBatch g, Camera3D Camera, DungeonCharacterMind Mind, PlayerCharacter Target)
        {
            if (Mind == null || Target == null || Target.CurrentHP <= 0 || !Mind.Visible(Target) || TextHelper.fntShadowFont == null)
            {
                return;
            }
        
            Vector3 At = Target.Position;
            Vector4 Clip = Vector4.Transform(new Vector4(At.X, At.Z + 38f, At.Y, 1f), Camera.View * Camera.Projection);
            if (Clip.W <= 0f || Clip.Z < 0f || Clip.Z > Clip.W || Math.Abs(Clip.X) > Clip.W || Math.Abs(Clip.Y) > Clip.W)
            {
                return;
            }
        
            Viewport Pane = g.GraphicsDevice.Viewport;
            Vector2 Screen = new Vector2((Clip.X / Clip.W + 1f) * Pane.Width * 0.5f, (1f - Clip.Y / Clip.W) * Pane.Height * 0.5f);
            Color TargetColor;
            if ((Target.DungeonMind != null && Target.DungeonMind.Member != null))
            {
                TargetColor = Color.LightGreen;
            }
            else
            {
                TargetColor = Color.OrangeRed;
            }
            TextHelper.DrawTextMiddleAligned(g, Target.Name + "   " + Target.CurrentHP + "/" + Target.MaxHP + " HP", Screen - new Vector2(0f, 20f), TargetColor);
            if (GameScreen.sprPixel != null)
            {
                Rectangle Bar = new Rectangle((int)Screen.X - 40, (int)Screen.Y, 80, 5);
                g.Draw(GameScreen.sprPixel, Bar, Color.Black);
                Bar.Width = (int)(80f * MathHelper.Clamp(Target.CurrentHP / (float)Math.Max(1, Target.MaxHP), 0f, 1f));
                g.Draw(GameScreen.sprPixel, Bar, TargetColor);
            }
        }

        public static void DrawHotbar(CustomSpriteBatch g, PlayerCharacter Character)
        {
            if (TextHelper.fntShadowFont == null || Character == null)
            {
                return;
            }
        
            int Count = Math.Min(10, Character.Combat.CombatSpellLoadout.Count);
            int Width = g.GraphicsDevice.Viewport.Width;
            int Height = g.GraphicsDevice.Viewport.Height;
            int SlotWidth = Math.Min(160, Width / Math.Max(1, Count));
            int Left = (Width - SlotWidth * Count) / 2;
            for (int C = 0; C < Count; C++)
            {
                SpellCard Card = Character.Combat.CombatSpellLoadout[C];
                int X = Left + C * SlotWidth;
                string Resources;
                if (Card.Cantrip)
                {
                    Resources = "Cantrip";
                }
                else
                {
                    Resources = "Slots " + Character.Combat.Slots[Card.BaseRank];
                }
                bool Ready = !Character.Combat.Incapacitated && !Character.DungeonMind.WindingUp && Character.SwingRemaining <= 0d && (Card.Cantrip || Character.Combat.Slots[Card.BaseRank] > 0);
                if (GameScreen.sprPixel != null)
                {
                    g.Draw(GameScreen.sprPixel, new Rectangle(X + 2, Height - 58, SlotWidth - 4, 54), new Color(0, 0, 0, 200));
                }
        
                string LabelAdjustment;

                if (C == 9)
                {
                    LabelAdjustment = "0";
                }
                else
                {
                    LabelAdjustment = (C + 1).ToString();
                }

                string Label = (LabelAdjustment) + "  " + Card.Name;
                float Scale = Math.Min(1f, (SlotWidth - 12f) / TextHelper.fntShadowFont.MeasureString(Label).X);
                Color SelectedTextColor;

                if (Ready)
                {
                    SelectedTextColor = Color.White;
                }
                else
                {
                    SelectedTextColor = Color.Gray;
                }

                TextHelper.DrawText(g, Label, new Vector2(X + 6, Height - 54), SelectedTextColor, Scale);
                Color SelectedTextColor2;

                if (Ready)
                {
                    SelectedTextColor2 = Color.Gold;
                }
                else
                {
                    SelectedTextColor2 = Color.Gray;
                }

                TextHelper.DrawText(g, Resources, new Vector2(X + 6, Height - 30), SelectedTextColor2);
            }
        }
    }
}
