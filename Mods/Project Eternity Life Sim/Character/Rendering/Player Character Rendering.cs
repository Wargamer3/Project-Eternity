using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
        public void Draw2DOnMap(CustomSpriteBatch g, Vector3 Position, int SizeX, int SizeY, Color UnitColor)
        {
            g.Draw(SpriteMap, new Rectangle((int)Position.X, (int)Position.Y, SizeX, SizeY), null, UnitColor, 0f, new Vector2(SpriteMap.Width / 2, SpriteMap.Height / 2), SpriteEffects.None, 1 / Position.Y);
        }

        public Matrix BodyDrawWorld(Vector3 ChunkShift)
        {
            float DrawnScale;
            if (BodyScale > 0.01f)
            {
                DrawnScale = BodyScale;
            }
            else
            {
                DrawnScale = 1f;
            }
            ScaleMatrix = Matrix.CreateScale(DrawnScale);
            Vector3 Place = ChunkOrigin.ModelWorld(Position, ChunkShift);
            // Physics keeps the cylinder StandClearance above the mesh so it does not snag.
            // The skeleton is already at full length, so the feet cannot reach down across that gap.
            Place.Y -= GroundSkin();
            return ScaleMatrix * RotationMatrix * Matrix.CreateTranslation(Place);
        }

        // How far the posed body is being held above the ground it is standing on.
        // A jump stays airborne: only the standing skin is removed, and never more than that skin.
        float GroundSkin()
        {
            if (WasInWater)
            {
                return 0f;
            }
            if (CurrentPose == Pose.MidAir)
            {
                return Jumping.RenderOffset;
            }

            float Above = Position.Z - TownGround(Position.X, Position.Y).Height;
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
            if (Life.Away.Busy)
            {
                return;
            }
        
        
            if (BodyModel == null && Unit3DSprite == null && Unit3DModel == null && !OnBike)
            {
                return;
            }
        
        
            if (OnBike && !DungeonPose)
            {
                RideBike.Draw(GraphicsDevice, this, View, Projection, ChunkShift);
            }
        
        
            WorldMatrix = BodyDrawWorld(ChunkShift);
            if (OnBike && !DungeonPose)
            {
                Vector3 Seat = WorldMatrix.Translation;
                Seat.Y += RideBike.Seat - 13;
                WorldMatrix.Translation = Seat;
            }
        
            float WetWorld = WorldMatrix.Translation.Y + WetLine;
            if (BodyModel != null)
            {
                BodyModel.Light = SkyDraw.CharacterLight(WorldMatrix);
        
                BodyModel.SetWet(WetWorld, WetAmount);
                BodyModel.Draw(View, Projection, WorldMatrix);
                LifeSimRenderResources RenderResources = LifeSimRenderResources.Get(GraphicsDevice, BodyModel.ModelContent);
                Weapon HeldWeapon = CurrentWeapon();
                if (HeldWeapon != null && HeldWeapon.Visual != null)
                {
                    HeldWeapon.Visual.DrawAt(RenderResources, View, Projection, TraversalEquipment.AttachmentWorld(this, HeldWeapon.Visual, WorldMatrix), BodyModel.Light);
                }
        
                WeaponVisual Shield = CarriedShieldVisual();
                if (Shield != null)
                {
                    Shield.DrawAt(RenderResources, View, Projection, TraversalEquipment.AttachmentWorld(this, Shield, WorldMatrix), BodyModel.Light);
                }
        
                return;
            }
        
        
            if (Unit3DSprite != null)
            {
                Unit3DSprite.SetViewMatrix(View);
                Unit3DSprite.Draw(GraphicsDevice);
                return;
            }
        
        
            if (Unit3DModel != null)
            {
                Unit3DModel.Draw(View, Projection, WorldMatrix);
            }
        }

        public override void Draw(CustomSpriteBatch g, Matrix View)
        {
            throw new NotImplementedException();
        }
    }
}
