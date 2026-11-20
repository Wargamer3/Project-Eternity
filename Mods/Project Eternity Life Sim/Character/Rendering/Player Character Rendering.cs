using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterRendering
    {
        private readonly PlayerCharacter Character;

        internal CharacterRendering(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public void Draw2DOnMap(CustomSpriteBatch g, Vector3 Position, int SizeX, int SizeY, Color UnitColor)
        {
            g.Draw(Character.SpriteMap, new Rectangle(Convert.ToInt32(Math.Truncate(Position.X)), Convert.ToInt32(Math.Truncate(Position.Y)), SizeX, SizeY), null, UnitColor, 0f, new Vector2(Character.SpriteMap.Width / 2, Character.SpriteMap.Height / 2), SpriteEffects.None, 1 / Position.Y);
        }

        public Matrix GetBodyWorld(Vector3 ChunkShift)
        {
            float DrawnScale;
            if (Character.Animation.BodyScale > 0.01f)
            {
                DrawnScale = Character.Animation.BodyScale;
            }
            else
            {
                DrawnScale = 1f;
            }
            Character.ScaleMatrix = Matrix.CreateScale(DrawnScale);
            Vector3 Place = ChunkOrigin.ModelWorld(Character.Position, ChunkShift);
            // Physics keeps the cylinder StandClearance above the mesh so it does not snag.
            // The skeleton is already at full length, so the feet cannot reach down across that gap.
            Place.Y -= GetGroundClearance();
            return Character.ScaleMatrix * Character.RotationMatrix * Matrix.CreateTranslation(Place);
        }

        // How far the posed body is being held above the ground it is standing on.
        // A jump stays airborne: only the standing skin is removed, and never more than that skin.
        float GetGroundClearance()
        {
            if (Character.Movement.WasInWater)
            {
                return 0f;
            }
            if (Character.Movement.CurrentPose == Pose.MidAir)
            {
                return Character.Movement.Jumping.RenderOffset;
            }

            float Above = Character.Position.Z - Character.Movement.TownGround(Character.Position.X, Character.Position.Y).Height;
            if (Above <= 0f)
            {
                return 0f;
            }

            if (Above < HeightField.StandClearance)
            {
                return Above;
            }
            else
            {
                return HeightField.StandClearance;
            }
        }

        public void Draw3DOnMap(GraphicsDevice GraphicsDevice, Matrix View, Matrix Projection, Vector3 ChunkShift)
        {
            if (Character.Life.Away.Busy)
            {
                return;
            }

            if (Character.Animation.BodyModel == null && Character.Unit3DSprite == null && Character.Unit3DModel == null && !Character.Movement.OnBike)
            {
                return;
            }

            if (Character.Movement.OnBike && !Character.Movement.DungeonPose)
            {
                RideBike.Draw(GraphicsDevice, Character, View, Projection, ChunkShift);
            }

            Character.WorldMatrix = GetBodyWorld(ChunkShift);
            if (Character.Movement.OnBike && !Character.Movement.DungeonPose)
            {
                Vector3 Seat = Character.WorldMatrix.Translation;
                Seat.Y += RideBike.Seat - 13;
                Character.WorldMatrix.Translation = Seat;
            }

            float WetWorld = Character.WorldMatrix.Translation.Y + Character.Movement.WetLine;
            if (Character.Animation.BodyModel != null)
            {
                Character.Animation.BodyModel.Light = SkyDraw.CharacterLight(Character.WorldMatrix);

                Character.Animation.BodyModel.SetWet(WetWorld, Character.Movement.WetAmount);
                Character.Animation.BodyModel.Draw(View, Projection, Character.WorldMatrix);
                LifeSimRenderResources RenderResources = LifeSimRenderResources.Get(GraphicsDevice, Character.Animation.BodyModel.ModelContent);
                Weapon HeldWeapon = Character.Combat.CurrentWeapon();
                if (HeldWeapon != null && HeldWeapon.Visual != null)
                {
                    HeldWeapon.Visual.DrawAt(RenderResources, View, Projection, Character.Movement.TraversalEquipment.AttachmentWorld(Character, HeldWeapon.Visual, Character.WorldMatrix), Character.Animation.BodyModel.Light);
                }

                WeaponVisual Shield = Character.Combat.CarriedShieldVisual();
                if (Shield != null)
                {
                    Shield.DrawAt(RenderResources, View, Projection, Character.Movement.TraversalEquipment.AttachmentWorld(Character, Shield, Character.WorldMatrix), Character.Animation.BodyModel.Light);
                }

                return;
            }

            if (Character.Unit3DSprite != null)
            {
                Character.Unit3DSprite.SetViewMatrix(View);
                Character.Unit3DSprite.Draw(GraphicsDevice);
                return;
            }

            if (Character.Unit3DModel != null)
            {
                Character.Unit3DModel.Draw(View, Projection, Character.WorldMatrix);
            }
        }
    }
}
