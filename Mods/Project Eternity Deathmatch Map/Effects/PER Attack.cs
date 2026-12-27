using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Attacks;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.DeathmatchMapScreen;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class PERAttack : Projectile3D
    {
        private readonly DeathmatchMap Map;
        public Attack ActiveAttack;
        public Squad Owner;
        public int PlayerIndex;//Only decrement TurnsRemaining if the current player index correspond
        private Vector3 _Position;
        public Vector3 Position { get => _Position; }
        public Attack3D Map3DComponent;
        public AnimatedModel Unit3DModel;
        public bool IsOnGround = false;//Follow slopes if on ground
        public bool AllowRicochet = true;//Follow 45 degree walls

        public PERAttack(Attack ActiveAttack, Squad Owner, int PlayerIndex, DeathmatchMap Map, Vector3 Position, Vector3 Speed, int Lifetime)
            : base(Lifetime)
        {
            this.ActiveAttack = ActiveAttack;
            this.Owner = Owner;
            this.PlayerIndex = PlayerIndex;
            this.Map = Map;
            this._Position = Position;
            this.Speed = Speed;

            if (!string.IsNullOrEmpty(ActiveAttack.PERAttributes.ProjectileAnimation.Path))
            {
                if (ActiveAttack.PERAttributes.ProjectileAnimation.IsAnimated)
                {
                    Map3DComponent = new Attack3D(GameScreen.GraphicsDevice, Map.Content.Load<Effect>("Shaders/Billboard 3D"), ActiveAttack.PERAttributes.ProjectileAnimation.ActualSprite.ActiveSprite, ActiveAttack.PERAttributes.ProjectileAnimation.ActualSprite.FrameCount);
                }
                else if (ActiveAttack.PERAttributes.ProjectileAnimation.ActualSprite != null)
                {
                    Map3DComponent = new Attack3D(GameScreen.GraphicsDevice, Map.Content.Load<Effect>("Shaders/Billboard 3D"), ActiveAttack.PERAttributes.ProjectileAnimation.ActualSprite.ActiveSprite, ActiveAttack.PERAttributes.ProjectileAnimation.ActualSprite.FrameCount);
                }
                else
                {
                    Map3DComponent = new Attack3D(GameScreen.GraphicsDevice, Map.Content.Load<Effect>("Shaders/Billboard 3D"), ActiveAttack.PERAttributes.ProjectileAnimation.StaticSprite, 1);
                }

                Map3DComponent.SetPosition(
                    Position.X,
                    Position.Z,
                    Position.Y);
            }

            Unit3DModel = ActiveAttack.PERAttributes.Projectile3DModel;
        }

        public void SetPosition(Vector3 NewPosition)
        {
            _Position = NewPosition;

            if (Map3DComponent != null)
            {
                Vector3 CurrentPosition = Position;
                if (IsOnGround)
                {
                    CurrentPosition = Map.GetFinalPosition(Position);
                }

                Map3DComponent.SetPosition(
                    CurrentPosition.X,
                    CurrentPosition.Z,
                    CurrentPosition.Y);
            }
        }

        public bool ProcessMovement(Vector3 NextPosition, Terrain ActiveTerrain)
        {
            bool IsAttackingSelf = NextPosition == Position;

            Stack<Tuple<int, int>> ListAttackTarget = new Stack<Tuple<int, int>>();

            Tuple<int, int> ActiveTarget = Map.CheckForEnemies(PlayerIndex, ActiveTerrain.WorldPosition, true);

            if (ActiveTarget != null)
            {
                if (Map.ListPlayer[ActiveTarget.Item1].ListSquad[ActiveTarget.Item2] == Owner && !IsAttackingSelf)
                {
                    return false;
                }

                if (ActiveAttack.ExplosionOption.ExplosionRadius > 0)
                {
                    Map.AttackWithExplosion(PlayerIndex, Owner, ActiveAttack, NextPosition);
                }
                else
                {
                    ListAttackTarget.Push(ActiveTarget);
                    Map.AttackDirectly(PlayerIndex, Map.ListPlayer[PlayerIndex].ListSquad.IndexOf(Owner), ActiveAttack, new List<Vector3>(), ListAttackTarget);
                }

                return true;
            }
            else if (ActiveTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex)
            {
                DamageTemporaryTerrain(ActiveTerrain);

                if (ActiveAttack.ExplosionOption.ExplosionRadius > 0)
                {
                    Map.AttackWithExplosion(PlayerIndex, Owner, ActiveAttack, Position);
                }

                return true;
            }

            SetPosition(NextPosition);

            if (!Map.IsInsideLayers(Position))
            {
                return true;
            }

            return false;
        }

        public static List<MovementAlgorithmTile> PredictAttackMovement(DeathmatchMap Map, Vector3 StartWorldPosition, Vector3 TargetWorldPosition)
        {
            DeathmatchMap OwnerMap = Map.GetMapAtPosition(StartWorldPosition);
            Vector3 HalfLayer = new Vector3(0, 0, 0.5f);
            Vector3 StartGridPosition = Map.ConvertToGridDistance(OwnerMap.ConvertToLocalPosition(StartWorldPosition)) + HalfLayer;
            Vector3 TargetGridPosition = Map.ConvertToGridDistance(OwnerMap.ConvertToLocalPosition(TargetWorldPosition)) + HalfLayer;
            List<MovementAlgorithmTile> ListCrossedTerrain = new List<MovementAlgorithmTile>();

            Vector3 Diff = TargetGridPosition - StartGridPosition;
            Diff.Normalize();

            Terrain NextTerrain = Map.GetTerrain(StartWorldPosition);
            ListCrossedTerrain.Add(NextTerrain);

            float Progress = 0;

            int LastX = (int)StartGridPosition.X;
            int LastY = (int)StartGridPosition.Y;
            int LastZ = (int)StartGridPosition.Z;
            int CurrentX = (int)StartGridPosition.X;
            int CurrentY = (int)StartGridPosition.Y;
            int CurrentZ = (int)StartGridPosition.Z;
            int NextX;
            int NextY;
            int NextZ;

            while (NextTerrain != null)
            {
                Progress += 1;

                NextX = (int)(StartGridPosition.X + Progress * Diff.X);
                NextY = (int)(StartGridPosition.Y + Progress * Diff.Y);
                NextZ = (int)(StartGridPosition.Z + Progress * Diff.Z);

                if (NextX < 0 || NextX >= OwnerMap.MapSize.X || NextY < 0 || NextY >= OwnerMap.MapSize.Y || NextZ < 0 || NextZ >= OwnerMap.LayerManager.ListLayer.Count)
                {
                    break;
                }

                #region Corners

                if (CurrentX != NextX && (CurrentY != NextY || CurrentZ != NextZ)
                    || CurrentY != NextY && (CurrentX != NextX || CurrentZ != NextZ)
                    || CurrentZ != NextZ && (CurrentX != NextX || CurrentY != NextY))
                {
                    int CornerNextX = NextX;
                    int CornerNextY = NextY;
                    int CornerNextZ = NextZ;

                    if (LastX == CurrentX)
                    {
                        CornerNextX = CurrentX;
                    }
                    else if (LastY == CurrentY)
                    {
                        CornerNextY = CurrentY;
                    }
                    else
                    {
                        CornerNextZ = CurrentZ;
                    }

                    if (CornerNextX < 0 || CornerNextX >= OwnerMap.MapSize.X || CornerNextY < 0 || CornerNextY >= OwnerMap.MapSize.Y || CornerNextZ < 0 || CornerNextZ >= OwnerMap.LayerManager.ListLayer.Count)
                    {
                        break;
                    }

                    NextTerrain = OwnerMap.GetTerrainAtGridPosition(CornerNextX, CornerNextY, CornerNextZ);

                    CurrentX = CornerNextX;
                    CurrentY = CornerNextY;
                    CurrentZ = CornerNextZ;

                    if (!ListCrossedTerrain.Contains(NextTerrain))
                    {
                        ListCrossedTerrain.Add(NextTerrain);
                    }

                    if (NextTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex)
                    {
                        break;
                    }

                    Tuple<int, int> ActiveCornerTarget = Map.CheckForEnemies(Map.ActivePlayerIndex, NextTerrain.WorldPosition, true);

                    if (ActiveCornerTarget != null)
                    {
                        break;
                    }
                }

                #endregion

                NextTerrain = OwnerMap.GetTerrainAtGridPosition(NextX, NextY, NextZ);

                if (!ListCrossedTerrain.Contains(NextTerrain))
                {
                    ListCrossedTerrain.Add(NextTerrain);
                }

                if (NextTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex)
                {
                    break;
                }

                Tuple<int, int> ActiveTarget = Map.CheckForEnemies(Map.ActivePlayerIndex, NextTerrain.WorldPosition, true);

                if (ActiveTarget != null)
                {
                    break;
                }

                LastX = CurrentX;
                LastY = CurrentY;
                LastZ = CurrentZ;

                CurrentX = NextX;
                CurrentY = NextY;
                CurrentZ = NextZ;
            }

            return ListCrossedTerrain;
        }

        public List<Terrain> GetCrossedTerrain(Vector3 NextWorldPosition)
        {
            DeathmatchMap OwnerMap = Map.GetMapAtPosition(Position);
            Vector3 StartGridPosition = Map.ConvertToGridDistance(OwnerMap.ConvertToLocalPosition(Position));
            Vector3 NextGridPosition = Map.ConvertToGridDistance(OwnerMap.ConvertToLocalPosition(NextWorldPosition));
            List<Terrain> ListCrossedTerrain = new List<Terrain>();

            Vector3 Diff = NextGridPosition - StartGridPosition;
            float DistanceToTravel = Diff.Length();
            Diff.Normalize();

            Terrain NextTerrain = Map.GetTerrain(Position);
            float Progress = 0;

            int LastX = (int)StartGridPosition.X;
            int LastY = (int)StartGridPosition.Y;
            int LastZ = (int)StartGridPosition.Z;
            int CurrentX = (int)StartGridPosition.X;
            int CurrentY = (int)StartGridPosition.Y;
            int CurrentZ = (int)StartGridPosition.Z;
            int NextX;
            int NextY;
            int NextZ;


            while (NextTerrain != null)
            {
                Progress += 1;
                NextX = (int)(StartGridPosition.X + Progress * Diff.X);
                NextY = (int)(StartGridPosition.Y + Progress * Diff.Y);
                NextZ = (int)(StartGridPosition.Z + Progress * Diff.Z);

                if (NextX < 0 || NextX >= OwnerMap.MapSize.X || NextY < 0 || NextY >= OwnerMap.MapSize.Y || NextZ < 0 || NextZ >= OwnerMap.LayerManager.ListLayer.Count)
                {
                    break;
                }

                #region Corners

                if (CurrentX != NextX && (CurrentY != NextY || CurrentZ != NextZ)
                    || CurrentY != NextY && (CurrentX != NextX || CurrentZ != NextZ)
                    || CurrentZ != NextZ && (CurrentX != NextX || CurrentY != NextY))
                {
                    int CornerNextX = NextX;
                    int CornerNextY = NextY;
                    int CornerNextZ = NextZ;

                    if (LastX == CurrentX)
                    {
                        CornerNextX = CurrentX;
                    }
                    else if (LastY == CurrentY)
                    {
                        CornerNextY = CurrentY;
                    }
                    else
                    {
                        CornerNextZ = CurrentZ;
                    }

                    if (CornerNextX < 0 || CornerNextX >= OwnerMap.MapSize.X || CornerNextY < 0 || CornerNextY >= OwnerMap.MapSize.Y || CornerNextZ < 0 || CornerNextZ >= OwnerMap.LayerManager.ListLayer.Count)
                    {
                        break;
                    }

                    NextTerrain = OwnerMap.GetTerrainAtGridPosition(CornerNextX, CornerNextY, CornerNextZ);

                    CurrentX = CornerNextX;
                    CurrentY = CornerNextY;
                    CurrentZ = CornerNextZ;

                    if (!ListCrossedTerrain.Contains(NextTerrain))
                    {
                        ListCrossedTerrain.Add(NextTerrain);
                    }

                    if (NextTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex)
                    {
                        break;
                    }

                    Tuple<int, int> ActiveCornerTarget = Map.CheckForEnemies(Map.ActivePlayerIndex, NextTerrain.WorldPosition, true);

                    if (ActiveCornerTarget != null)
                    {
                        break;
                    }
                }

                #endregion

                NextTerrain = OwnerMap.GetTerrainAtGridPosition(NextX, NextY, NextZ);

                if (!ListCrossedTerrain.Contains(NextTerrain))
                {
                    ListCrossedTerrain.Add(NextTerrain);
                }

                if (Progress >= DistanceToTravel || NextTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex)
                {
                    break;
                }

                LastX = CurrentX;
                LastY = CurrentY;
                LastZ = CurrentZ;

                CurrentX = NextX;
                CurrentY = NextY;
                CurrentZ = NextZ;
            }

            return ListCrossedTerrain;
        }

        public void DestroySelf()
        {
            Map.ListPERAttack.Remove(this);
        }

        private void DamageTemporaryTerrain(Terrain HitTerrain)
        {
            DeathmatchMap OwnerMap = Map.GetOwnerMap(HitTerrain);
            Vector3 GridPosition = new Vector3(HitTerrain.GridPosition.X, HitTerrain.GridPosition.Y, HitTerrain.LayerIndex);
            DestructibleTerrain TemporaryTerrain;

            if (OwnerMap.DicTemporaryTerrain.TryGetValue(GridPosition, out TemporaryTerrain))
            {
                OwnerMap.DicTemporaryTerrain.Remove(GridPosition);

                MapLayer ActiveLayer = OwnerMap.LayerManager.ListLayer[(int)GridPosition.Z];
                for (int P = 0; P < ActiveLayer.ListProp.Count; P++)
                {
                    if (ActiveLayer.ListProp[P].Position == GridPosition)
                    {
                        ActiveLayer.ListProp.RemoveAt(P);
                    }
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            throw new NotImplementedException();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            throw new NotImplementedException();
        }

        public override void SetAngle(float Angle)
        {
            throw new NotImplementedException();
        }
    }
}
