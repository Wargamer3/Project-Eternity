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
        public static PlayerCharacter AimTarget(DungeonCharacterMind Mind, Camera3D Camera, IEnumerable<PlayerCharacter> TargetCharactersToCheck, bool EnemiesOnly = false)
        {
            if (Mind == null || Camera == null)
            {
                return null;
            }
        
            Matrix ViewProjection = Camera.View * Camera.Projection;
            PlayerCharacter Best = null;
            float BestDistance = float.MaxValue;
            foreach (PlayerCharacter TargetToCheck in TargetCharactersToCheck)
            {
                if (TargetToCheck == null || TargetToCheck == Mind.Owner || !Mind.Observable(TargetToCheck))
                {
                    continue;
                }
        
                bool EnemiesOnlyCondition = EnemiesOnly;

                if (EnemiesOnlyCondition)
                {
                    DungeonCharacterMind DungeonMind2 = TargetToCheck.DungeonMind;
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
                
                    EnemiesOnlyCondition = (Kind2 != DungeonPersonKind.Monster || TargetToCheck.CurrentHP <= 0 || TargetToCheck.Combat.Incapacitated);
                }

                if (EnemiesOnlyCondition)
                {
                    continue;
                }
        
                Vector3 At = TargetToCheck.Position;
                Vector4 Clip = Vector4.Transform(new Vector4(At.X, At.Z + 24f, At.Y, 1f), ViewProjection);
                if (Clip.W <= 0f || Clip.Z < 0f || Clip.Z > Clip.W || Math.Abs(Clip.X) > Clip.W || Math.Abs(Clip.Y) > Clip.W)
                {
                    continue;
                }
        
                float Aspect = Math.Abs(Camera.Projection.M22 / Camera.Projection.M11);
                float Distance = new Vector2(Clip.X / Clip.W * Aspect, Clip.Y / Clip.W).LengthSquared();
                if (Distance < BestDistance)
                {
                    Best = TargetToCheck;
                    BestDistance = Distance;
                }
            }
        
            return Best;
        }

        public static PlayerCharacter AimEnemy(DungeonCharacterMind Mind, Camera3D Camera)
        {
            return AimTarget(Mind, Camera, Mind.Owner.AI.Belief.ListVisibleCharacter, true);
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
    }
}
