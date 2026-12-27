using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class MovementAnimations
    {
        public Dictionary<UnitMapComponent, Vector3> DicMovingMapUnitByPosition;
        public Dictionary<UnitMapComponent, List<Vector3>> DicMovingMapUnitByNextPosition;
        public bool IsBlocking;

        public MovementAnimations()
        {
            IsBlocking = true;
            DicMovingMapUnitByPosition = new Dictionary<UnitMapComponent, Vector3>();
            DicMovingMapUnitByNextPosition = new Dictionary<UnitMapComponent, List<Vector3>>();
        }

        public void Add(UnitMapComponent MovingMapUnit, Vector3 StartPosition, Vector3 FinalPosition)
        {
            IsBlocking = true;
            DicMovingMapUnitByPosition.Add(MovingMapUnit, StartPosition);
            DicMovingMapUnitByNextPosition.Add(MovingMapUnit, new List<Vector3>() { FinalPosition });
        }

        public void Add(UnitMapComponent MovingMapUnit, Vector3 StartPosition, List<Vector3> ListNextPosition, bool IsBlocking = false)
        {
            this.IsBlocking = IsBlocking;
            DicMovingMapUnitByPosition.Add(MovingMapUnit, StartPosition);
            DicMovingMapUnitByNextPosition.Add(MovingMapUnit, new List<Vector3>(ListNextPosition));
        }

        public bool Contains(UnitMapComponent MovingMapUnit)
        {
            return DicMovingMapUnitByPosition.ContainsKey(MovingMapUnit);
        }

        public Vector3 GetPosition(UnitMapComponent MovingMapUnit)
        {
            return DicMovingMapUnitByPosition[MovingMapUnit];
        }

        public void MoveSquad(GameTime gameTime, BattleMap Map, float MovementSpeed = 2f)
        {
            if (Map.UpdateCamera(gameTime))
            {
                return;
            }

            MovementSpeed = (float)(MovementSpeed * gameTime.ElapsedGameTime.TotalSeconds * Map.TileSize.X);
            List<UnitMapComponent> ListRemovedSquad = new List<UnitMapComponent>();

            foreach(KeyValuePair<UnitMapComponent, List<Vector3>> ActiveUnitMap in DicMovingMapUnitByNextPosition)
            {
                Vector3 NextPosition = ActiveUnitMap.Value[0] + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
                Vector3 UpdatedPosition = DicMovingMapUnitByPosition[ActiveUnitMap.Key];

                if (Map.HasTeleporterBetween(UpdatedPosition, NextPosition))
                {
                    UpdatedPosition.X = NextPosition.X;
                    UpdatedPosition.Y = NextPosition.Y;
                }

                if (UpdatedPosition.X < NextPosition.X)
                {
                    UpdatedPosition.X += MovementSpeed;
                    if (UpdatedPosition.X > NextPosition.X)
                        UpdatedPosition.X = NextPosition.X;
                }
                else if (UpdatedPosition.X > NextPosition.X)
                {
                    UpdatedPosition.X -= MovementSpeed;
                    if (UpdatedPosition.X < NextPosition.X)
                        UpdatedPosition.X = NextPosition.X;
                }
                else
                {
                    UpdatedPosition.X = NextPosition.X;
                }

                if (UpdatedPosition.Y < NextPosition.Y)
                {
                    UpdatedPosition.Y += MovementSpeed;
                    if (UpdatedPosition.Y > NextPosition.Y)
                        UpdatedPosition.Y = NextPosition.Y;
                }
                else if (UpdatedPosition.Y > NextPosition.Y)
                {
                    UpdatedPosition.Y -= MovementSpeed;
                    if (UpdatedPosition.Y < NextPosition.Y)
                        UpdatedPosition.Y = NextPosition.Y;
                }
                else
                {
                    UpdatedPosition.Y = NextPosition.Y;
                }

                Vector3 Movement = UpdatedPosition - DicMovingMapUnitByPosition[ActiveUnitMap.Key];
                if (UpdatedPosition.X == NextPosition.X && UpdatedPosition.Y == NextPosition.Y)
                {
                    Movement.Z = NextPosition.Z - DicMovingMapUnitByPosition[ActiveUnitMap.Key].Z;
                }

                UpdatedPosition = Map.GetNextPosition(DicMovingMapUnitByPosition[ActiveUnitMap.Key], Movement);

                DicMovingMapUnitByPosition[ActiveUnitMap.Key] = UpdatedPosition;

                if (UpdatedPosition.X == NextPosition.X && UpdatedPosition.Y == NextPosition.Y && UpdatedPosition.Z == NextPosition.Z)
                {
                    if (ActiveUnitMap.Value.Count > 1)
                    {
                        NextPosition = ActiveUnitMap.Value[1] + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
                        if (UpdatedPosition.X < NextPosition.X)
                        {
                            ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionRight;
                        }
                        else if (UpdatedPosition.X > NextPosition.X)
                        {
                            ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionLeft;
                        }
                        else if (UpdatedPosition.Y < NextPosition.Y)
                        {
                            ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionDown;
                        }
                        else if (UpdatedPosition.Y > NextPosition.Y)
                        {
                            ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionUp;
                        }
                    }

                    ListRemovedSquad.Add(ActiveUnitMap.Key);
                }
            }

            foreach (UnitMapComponent RemovedSquad in ListRemovedSquad)
            {
                DicMovingMapUnitByNextPosition[RemovedSquad].RemoveAt(0);

                if (DicMovingMapUnitByNextPosition[RemovedSquad].Count == 0)
                {
                    DicMovingMapUnitByPosition.Remove(RemovedSquad);
                    DicMovingMapUnitByNextPosition.Remove(RemovedSquad);
                }
            }

            ListRemovedSquad.Clear();

            if (InputHelper.InputConfirmPressed() || InputHelper.InputCancelReleased())
            {
                Map.OnlinePlayers.ExecuteAndSend(new Online.BattleMapLobyScriptHolder.SkipSquadMovementScript(Map));
            }
        }

        public void Skip(Point TileSize)
        {
            // Animated positions are tile centers; queued waypoints are tile corners.
            Vector3 CenterOffset = new Vector3(TileSize.X / 2, TileSize.Y / 2, 0);
            foreach (KeyValuePair<UnitMapComponent, List<Vector3>> ActiveUnitMap in DicMovingMapUnitByNextPosition)
            {
                Vector3 StartPosition = DicMovingMapUnitByPosition[ActiveUnitMap.Key];
                Vector3 LastPosition = DicMovingMapUnitByPosition[ActiveUnitMap.Key];

                if (ActiveUnitMap.Value.Count == 1)
                {
                    LastPosition = ActiveUnitMap.Value[ActiveUnitMap.Value.Count - 1] + CenterOffset;
                }
                else if (ActiveUnitMap.Value.Count > 1)
                {
                    StartPosition = ActiveUnitMap.Value[ActiveUnitMap.Value.Count - 2] + CenterOffset;
                    LastPosition = ActiveUnitMap.Value[ActiveUnitMap.Value.Count - 1] + CenterOffset;
                }

                if (StartPosition.X < LastPosition.X)
                {
                    ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionRight;
                }
                else if (StartPosition.X > LastPosition.X)
                {
                    ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionLeft;
                }
                else if (StartPosition.Y < LastPosition.Y)
                {
                    ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionDown;
                }
                else if (StartPosition.Y > LastPosition.Y)
                {
                    ActiveUnitMap.Key.Direction = UnitMapComponent.DirectionUp;
                }
            }

            DicMovingMapUnitByPosition.Clear();
            DicMovingMapUnitByNextPosition.Clear();
        }

        public int Count
        {
            get
            {
                return DicMovingMapUnitByPosition.Count;
            }
        }
    }
}
