using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterRendering
    {
        // A person with a long weapon stays within this of its feet, in units.
        private const float BodyReach = 12f * PracticeMath.UnitsPerMeter;

        private readonly PlayerCharacter Character;
        private readonly List<Weapon> ListShownWeapon;
        // How much of the body is still there, for one that fades away: 1 for all of it.
        public float Opacity;

        internal CharacterRendering(PlayerCharacter Character)
        {
            this.Character = Character;
            ListShownWeapon = new List<Weapon>();
            Opacity = 1f;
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
            Matrix Facing = Character.ScaleMatrix * Character.RotationMatrix * Character.Movement.GroundMoves.Tilt.GetMatrix();
            if (Character.Movement.GroundMoves.Climb.IsOnWall())
            {
                return Facing * Matrix.CreateTranslation(ChunkOrigin.ModelWorld(Character.Movement.GroundMoves.Climb.GetDrawnPlace(), ChunkShift));
            }

            Vector3 Place = ChunkOrigin.ModelWorld(Character.Position, ChunkShift);
            // Physics keeps the cylinder StandClearance above the mesh so it does not snag.
            // The skeleton is already at full length, so the feet cannot reach down across that gap.
            Place.Y -= GetGroundClearance();
            Place += Vector3.TransformNormal(Character.Animation.LadderRootOffset(), Facing);
            Place += Character.Animation.GetSlideOffset();
            Place += Character.Movement.StepFollow.GetOffset();
            Place.Y += Character.Animation.Rest.GetLift();
            return Facing * Matrix.CreateTranslation(Place);
        }

        // Where the body is drawn: raised to the seat while it rides its bike.
        public Matrix GetDrawnWorld(Vector3 ChunkShift)
        {
            Matrix DrawnWorld = GetBodyWorld(ChunkShift);
            if (Character.Movement.OnBike)
            {
                DrawnWorld.Translation += new Vector3(0f, RideBike.Seat - 13, 0f);
            }

            return DrawnWorld;
        }

        // How far the posed body is being held above the ground it is standing on.
        // A jump stays airborne: only the standing skin is removed, and never more than that skin.
        public float GetGroundClearance()
        {
            // A scene places the feet themselves.
            if (Character.SceneHold != null || Character.Movement.WasInWater)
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

        // DrawsBody is false for the body the camera looks out of: only what it holds is drawn.
        public void Draw3DOnMap(GraphicsDevice GraphicsDevice, Matrix View, Matrix Projection, Vector3 ChunkShift, bool DrawsBody)
        {
            Draw3DOnMap(GraphicsDevice, View, Projection, ChunkShift, DrawsBody, 1f);
        }

        // Whether the body, with its wings, its weapons and those who follow it, may show in the view. WorldMatrix is where it stands in it.
        private bool IsNearView(Matrix View, Matrix Projection)
        {
            if (Character.Animation.Troop != null)
            {
                return true;
            }

            float Reach = Math.Max(BodyReach, Character.Animation.GetStandingHeight() * 4f);
            return new BoundingFrustum(View * Projection).Intersects(new BoundingSphere(Character.WorldMatrix.Translation, Reach));
        }

        // BodyOpacity draws a share of the body in a screen pattern, as an invisible ally seen through: 1 draws all of it. The Opacity of the body itself counts too.
        public void Draw3DOnMap(GraphicsDevice GraphicsDevice, Matrix View, Matrix Projection, Vector3 ChunkShift, bool DrawsBody, float BodyOpacity)
        {
            if (Character.Life.Away.Busy)
            {
                return;
            }

            if (Character.Animation.BodyModel == null && Character.Unit3DSprite == null && Character.Unit3DModel == null && !Character.Movement.OnBike)
            {
                return;
            }

            BodyOpacity *= Opacity;
            if (Character.SceneHold != null)
            {
                BodyOpacity *= Character.SceneHold.Opacity;
            }

            if (BodyOpacity <= 0f)
            {
                return;
            }

            if (Character.Movement.OnBike)
            {
                RideBike.Draw(GraphicsDevice, Character, View, Projection, ChunkShift);
            }

            Character.WorldMatrix = GetDrawnWorld(ChunkShift);
            if (Character.Animation.BodyModel != null)
            {
                ModelLight BodyLight = SkyDraw.CharacterLight(Character.WorldMatrix);
                float HiddenSky = RockCover.GetHiddenSky(Character.SharedMapContex.CurrentMapInfo, Character.Position.X, Character.Position.Y, Character.Position.Z + PracticeMath.UnitsPerMeter);
                BodyLight = LifeSimModelLighting.UnderRock(BodyLight, HiddenSky);
                LifeSimRenderResources RenderResources = LifeSimRenderResources.Get(GraphicsDevice, Character.Animation.BodyModel.ModelContent);
                bool IsLitByScene = Character.SceneHold != null && Character.SceneHold.Lighting.Enabled;
                if (IsLitByScene)
                {
                    RenderResources.ShowSceneLight(Character.SceneHold.Lighting, Character.SceneHold.RenderWorld);
                    if (Character.SceneHold.Lighting.LightDirections.Length > 0)
                    {
                        BodyLight = SceneCharacterLight.GetModelLight(Character.SceneHold.Lighting);
                    }
                }

                BodyLight.Ambient += Character.ActiveSpells.GetGlowColor();
                Character.Animation.BodyModel.Light = BodyLight;
                if (!IsNearView(View, Projection))
                {
                    Character.Animation.Projectiles.Draw(RenderResources, View, Projection, Character.Animation.BodyModel.Light);
                    if (IsLitByScene)
                    {
                        RenderResources.HideSceneLight();
                    }

                    return;
                }

                Character.DistantPace.WasSeen = true;
                Character.Animation.BodyModel.SetWet(Character.Movement.Wetness, Character.Animation.BodyScale);
                Character.Animation.BodyModel.SetOpacity(BodyOpacity);
                if (DrawsBody)
                {
                    Character.Animation.BodyModel.Draw(View, Projection, Character.WorldMatrix);
                    if (Character.Animation.Troop != null)
                    {
                        foreach (Matrix MemberWorld in Character.Animation.Troop.GetWorlds(Character, Character.WorldMatrix))
                        {
                            Character.Animation.BodyModel.Draw(View, Projection, MemberWorld);
                        }
                    }
                }

                DrinkBottle.Draw(GraphicsDevice, Character, View, Projection, Character.WorldMatrix);
                WeaponVisual Shield = Character.Combat.CarriedShieldVisual();
                Character.Animation.CopyShownWeapons(ListShownWeapon, Shield);
                foreach (Weapon ShownWeapon in ListShownWeapon)
                {
                    Matrix WeaponWorld = Character.Animation.GetWeaponWorld(ShownWeapon);
                    if (Character.Animation.BowDraw.HasArrow(ShownWeapon))
                    {
                        Character.Animation.BowDraw.Draw(RenderResources, ShownWeapon, WeaponWorld, View, Projection, Character.Animation.BodyModel.Light, BodyOpacity);
                        continue;
                    }

                    WeaponVisual HeldVisual = Character.Animation.GetHeldVisual(ShownWeapon);
                    if (HeldVisual.HasChain(RenderResources))
                    {
                        HeldVisual.DrawSwung(RenderResources, View, Projection, WeaponWorld, Character.Animation.BodyModel.Light, BodyOpacity,
                            Character.Animation.GetWeaponChain(ShownWeapon), ShownWeapon);
                        continue;
                    }

                    WeaponWorld = Character.Animation.BowDraw.GetLooseWorld(ShownWeapon, WeaponWorld);
                    HeldVisual.DrawAt(RenderResources, View, Projection, WeaponWorld, Character.Animation.BodyModel.Light, BodyOpacity);
                }

                if (Shield != null && Character.Animation.HasHumanSkeleton())
                {
                    Shield.DrawAt(RenderResources, View, Projection, Character.Movement.TraversalEquipment.AttachmentWorld(Character, Shield, Character.WorldMatrix), Character.Animation.BodyModel.Light, BodyOpacity);
                }

                Character.Animation.Projectiles.Draw(RenderResources, View, Projection, Character.Animation.BodyModel.Light);
                if (IsLitByScene)
                {
                    RenderResources.HideSceneLight();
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
