using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelHub3DStep : ActionPanelDeathmatch
    {
        private const string PanelName = "ActionPanelHub3DStep";

        private float CameraHeight = 50;
        private float CameraDistance = 75;

        private int ActivePlayerIndex;
        private int ActiveSquadIndex;
        private Squad HubSquad;
        private Camera3D Camera;
        public float Yaw;
        public float Pitch;
        public float Roll;

        private bool AffectedByGravity = true;
        private bool FallDamage = true;
        private float MaxInclineDeviationAllowed = 0.1f;

        public ActionPanelHub3DStep(DeathmatchMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelHub3DStep(DeathmatchMap Map, int ActivePlayerIndex, int ActiveSquadIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActiveSquadIndex = ActiveSquadIndex;

            this.HubSquad = Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex];
            HubSquad.IsOnGround = true;
        }

        public override void OnSelect()
        {
            Camera = new DefaultCamera(GameScreen.GraphicsDevice);
            Map.Camera3DOverride = Camera;
            Yaw = MathHelper.PiOver2;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            Vector3 NextTerrainRealPosition = Map.GetFinalPosition(HubSquad.Position);
            Vector3 LookAtTarget = new Vector3(NextTerrainRealPosition.X, NextTerrainRealPosition.Z + Map.LayerHeight, NextTerrainRealPosition.Y);

            Camera.CameraPosition3D = Vector3.Transform(new Vector3(0, 0, CameraDistance), Matrix.CreateRotationY(Yaw - MathHelper.PiOver2))
                + LookAtTarget;
            Camera.CameraPosition3D = Vector3.Transform(Camera.CameraPosition3D, Matrix.CreateTranslation(0f, CameraHeight, 0f));
            Camera.View = Matrix.CreateLookAt(Camera.CameraPosition3D, LookAtTarget, Vector3.Up);

            if (ActiveInputManager.InputUpHold())
            {
                Move(gameTime);
                //HubSquad.SetPosition(HubSquad.Position + Forward * (float)gameTime.ElapsedGameTime.TotalSeconds * 10);
            }
            if (ActiveInputManager.InputLeftHold())
            {
                Yaw += 3 * 1 * (float)gameTime.ElapsedGameTime.TotalSeconds;
            }
            if (ActiveInputManager.InputRightHold())
            {
                Yaw += 3 * -1 * (float)gameTime.ElapsedGameTime.TotalSeconds;
            }

            HubSquad.Direction = MathHelper.ToDegrees(Yaw) + 90;

            Matrix World = Matrix.CreateTranslation(new Vector3(0, 0, 0)) * Matrix.CreateFromYawPitchRoll(Yaw, Pitch, Roll) * Matrix.CreateTranslation(HubSquad.Position);

        }

        private void Move(GameTime gameTime)
        {
            Matrix RotationMatrix = Matrix.CreateFromYawPitchRoll(Yaw - MathHelper.PiOver2, Pitch, Roll);
            Vector3 Forward = Vector3.Transform(Vector3.Forward, RotationMatrix);
            Forward = new Vector3(Forward.X, Forward.Z, Forward.Y);
            Terrain StartTerrain = Map.GetTerrain(HubSquad.Position);

            double Movement = gameTime.ElapsedGameTime.TotalSeconds * 2;

            Vector3 NextPosition = HubSquad.Position + Map.ConvertToWorldDistance(Forward * (float)Movement);

            if (AffectedByGravity && !HubSquad.IsOnGround)
            {
                NextPosition -= Map.ConvertToWorldDistance(new Vector3(0, 0, 16 * (float)Movement));
            }

            if (!Map.IsInsideLayers(NextPosition))
            {
                HubSquad.IsOnGround = true;

                if (FallDamage)
                {
                }

                return;
            }

            float MaxIncline = MaxInclineDeviationAllowed * Map.LayerHeight;
            Terrain NextTerrain = Map.GetTerrain(NextPosition);
            Vector3 NextTerrainRealPosition = Map.GetFinalPosition(NextPosition);
            float Incline = NextPosition.Z - HubSquad.LastRealPosition.Z;
            if (HubSquad.IsOnGround)
            {
                Incline = NextTerrainRealPosition.Z - HubSquad.LastRealPosition.Z;
            }

            if (HubSquad.IsOnGround && NextTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex && HubSquad.LastRealPosition.Z + MaxIncline < Map.LayerManager.ListLayer.Count * Map.LayerHeight)
            {
                Terrain UpperNextTerrain = Map.GetTerrain(new Vector3(NextPosition.X, NextPosition.Y, NextPosition.Z + MaxIncline));
                if (UpperNextTerrain != NextTerrain)
                {
                    Vector3 UpperNextTerrainRealPosition = Map.GetFinalPosition(NextPosition);
                    Incline = UpperNextTerrainRealPosition.Z - HubSquad.LastRealPosition.Z;
                }
            }

            if (Incline > 0 && Incline < MaxIncline && HubSquad.Speed.Z == 0)
            {
                HubSquad.SetPosition(NextPosition);
                HubSquad.IsOnGround = true;
            }
            else if (!HubSquad.IsOnGround && StartTerrain != NextTerrain && NextPosition.Z < NextTerrainRealPosition.Z && NextTerrain.TerrainTypeIndex == UnitStats.TerrainLandIndex)
            {
                NextPosition.Z = NextTerrain.WorldPosition.Z;
                HubSquad.SetPosition(NextPosition);

                HubSquad.IsOnGround = true;

                if (FallDamage)
                {
                }
            }
            else
            {
                HubSquad.SetPosition(NextPosition);
            }


            HubSquad. SetPosition(NextPosition);
            HubSquad.LastRealPosition = NextTerrainRealPosition;
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActiveSquadIndex = BR.ReadInt32();
            HubSquad = Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendInt32(ActiveSquadIndex);
        }

        protected override ActionPanel Copy()
        {
            throw new NotImplementedException();
        }
        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
