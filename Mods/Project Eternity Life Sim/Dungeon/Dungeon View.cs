using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonView
    {
        public const float Cell = 32f;
        public const float Rise = 32f;

        public static Vector3 PortalStairScale => new Vector3(Cell / 5f, Rise / 4f, Cell / 4f);

        public static string HealthText(PlayerCharacter Character)
        {
            if (Character == null)
            {
                return "HP unavailable: no party character";
            }

            string Text = "HP " + Character.CurrentHP + " / " + Character.MaxHP;
            if (Character.MaxHP <= 0)
            {
                Text += " (HP not initialized)";
            }
            if (Character.Combat.Dead)
            {
                Text += " - Dead";
            }
            else if (Character.Combat.Dying)
            {
                Text += " - Dying " + Character.Combat.DyingValue;
            }
            else if (Character.Combat.KnockedOut)
            {
                Text += " - Unconscious";
            }
            else if (Character.MaxHP > 0 && Character.CurrentHP <= 0)
            {
                Text += " - Incapacitated";
            }
            return Text;
        }

        public static Vector3 Spot(int X, int Y, int Height)
        {
            return new Vector3((X + 0.5f) * Cell, Height * Rise, (Y + 0.5f) * Cell);
        }

        public static bool Pick(DungeonFloor Floor, Ray Ray, float Distance, out Point Cell)
        {
            Cell = new Point();
            if (!PickPosition(Floor, Ray, Distance, out Vector3 Position))
            {
                return false;
            }
            Cell = new Point((int)Math.Floor(Position.X / DungeonView.Cell), (int)Math.Floor(Position.Z / DungeonView.Cell));
            return true;
        }

        public static bool PickPosition(DungeonFloor Floor, Ray Ray, float Distance, out Vector3 Position)
        {
            Position = Vector3.Zero;
            if (Floor == null || !float.IsFinite(Distance) || Distance <= 0f)
            {
                return false;
            }

            bool Found = false;
            float Nearest = Distance;
            foreach (DungeonCell ActiveCell in Floor.Cells)
            {
                if ((ActiveCell == null || ActiveCell.Walkable() != true))
                {
                    continue;
                }

                Vector3 Center = Spot(ActiveCell.X, ActiveCell.Y, ActiveCell.Height);
                Center.Y = DungeonRun.GroundAt(Floor, Center.X, Center.Z);
                float SlopeX = DungeonRun.GroundAt(Floor, Center.X + 1f, Center.Z) - Center.Y;
                float SlopeZ = DungeonRun.GroundAt(Floor, Center.X, Center.Z + 1f) - Center.Y;
                Vector3 Normal = Vector3.Normalize(new Vector3(-SlopeX, 1f, -SlopeZ));
                float? Along = Ray.Intersects(new Plane(Normal, -Vector3.Dot(Normal, Center)));
                if (!Along.HasValue || Along.Value > Nearest)
                {
                    continue;
                }
                Vector3 At = Ray.Position + Ray.Direction * Along.Value;
                if (At.X >= ActiveCell.X * DungeonView.Cell && At.X < (ActiveCell.X + 1) * DungeonView.Cell && At.Z >= ActiveCell.Y * DungeonView.Cell && At.Z < (ActiveCell.Y + 1) * DungeonView.Cell)
                {
                    Position = At;
                    Nearest = Along.Value;
                    Found = true;
                }
            }

            return Found;
        }

        public static Vector2 MoveCursor(DungeonFloor Floor, Vector2 Position, Vector2 Direction, float Seconds, float Yaw = 0f)
        {
            if (Direction.LengthSquared() > 1f)
            {
                Direction.Normalize();
            }
            Vector3 RenderDirection = LifeSimFreeCamera.GroundDirection(Direction, Yaw);
            Position += new Vector2(RenderDirection.X, RenderDirection.Z) * (MapCursor.Speed / Cell) * Seconds;
            return new Vector2(MathHelper.Clamp(Position.X, 0f, Floor.Width - 0.001f), MathHelper.Clamp(Position.Y, 0f, Floor.Height - 0.001f));
        }

        public static void Frame(Camera3D Camera, DungeonRun Run, string Id)
        {
            if (Camera == null || Run == null || string.IsNullOrEmpty(Id))
            {
                return;
            }

            int X;
            int Y;
            if (!Run.CellX.TryGetValue(Id, out X) || !Run.CellY.TryGetValue(Id, out Y))
            {
                return;
            }

            Run.Settle(Id);
            float Xf;
            float Yf;
            Vector3 Focus = Spot(X, Y, 0);
            if (Run.PosX.TryGetValue(Id, out Xf) && Run.PosY.TryGetValue(Id, out Yf))
            {
                Focus = new Vector3(Xf, 0f, Yf);
            }

            Focus.Y = 20f;
            LifeSimFreeCamera.Frame(Camera, Focus, 160f);
        }

        public static string SpellFeedback(DungeonCharacterMind Viewer, PlayerCharacter Character)
        {
            bool ViewerCondition = Viewer == null;

            if (!ViewerCondition)
            {
                PlayerCharacter Character2 = Character;
                DungeonRun Run2 = null;
                if (Character2 != null)
                {
                    DungeonCharacterMind DungeonMind2 = Character2.DungeonMind;
                    DungeonRun Run3 = null;
                    if (DungeonMind2 != null)
                    {
                        Run3 = DungeonMind2.Run;
                    }
            
                    Run2 = Run3;
                }
            
                ViewerCondition = Run2 != Viewer.Run;
            }

            if (ViewerCondition || Character.DungeonMind.Floor != Viewer.Floor || Character != Viewer.Owner && !Viewer.Visible(Character))
            {
                return "";
            }

            return Character.DungeonMind.SpellFeedback;
        }

        public static void DrawSpellFeedback(CustomSpriteBatch g, Camera3D Camera, DungeonCharacterMind Viewer)
        {
            if (Viewer == null)
            {
                return;
            }
        
        
            Matrix ViewProjection = Camera.View * Camera.Projection;
            foreach (KeyValuePair<PlayerCharacter, Vector3> ActiveBody in Viewer.Run.FloorBodies(Viewer.Floor))
            {
                if (ActiveBody.Key.DungeonMind == null || string.IsNullOrEmpty(ActiveBody.Key.DungeonMind.SpellFeedback) && string.IsNullOrEmpty(ActiveBody.Key.DungeonMind.CombatFeedback))
                {
                    continue;
                }
        
        
                string Message = SpellFeedback(Viewer, ActiveBody.Key);
                if (ActiveBody.Key != Viewer.Owner && !Viewer.Observable(ActiveBody.Key))
                {
                    continue;
                }
        
        
                Vector3 At = ActiveBody.Value;
                Vector4 Clip = Vector4.Transform(new Vector4(At.X, At.Z + 48f, At.Y, 1f), ViewProjection);
                if (Clip.W <= 0f || Clip.Z < 0f || Clip.Z > Clip.W || Math.Abs(Clip.X) > Clip.W || Math.Abs(Clip.Y) > Clip.W)
                {
                    continue;
                }
        
        
                Vector2 Screen = new Vector2((Clip.X / Clip.W + 1f) * g.GraphicsDevice.Viewport.Width * 0.5f, (1f - Clip.Y / Clip.W) * g.GraphicsDevice.Viewport.Height * 0.5f);
                if (!string.IsNullOrEmpty(Message))
                {
                    TextHelper.DrawTextMiddleAligned(g, Message, Screen, ActiveBody.Key.DungeonMind.SpellFeedbackColor);
                }
        
                if (!string.IsNullOrEmpty(ActiveBody.Key.DungeonMind.CombatFeedback))
                {
                    TextHelper.DrawTextMiddleAligned(g, ActiveBody.Key.DungeonMind.CombatFeedback, Screen - new Vector2(0f, 20f), ActiveBody.Key.DungeonMind.CombatFeedbackColor);
                }
            }
        }
    }

}
