using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.AI;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.DeathmatchMapScreen;
using ProjectEternity.GameScreens.BattleMapScreen.Server;

namespace ProjectEternity.AI.DeathmatchMapScreen
{
    public sealed partial class DeathmatchScriptHolder
    {
        public class MoveTowardClosestEnemy : DeathmatchScript, ScriptEvaluator
        {
            public MoveTowardClosestEnemy()
                : base(150, 50, "Move Toward Closest Enemy", new string[0], new string[0])
            {
            }

            public void Evaluate(GameTime gameTime, object Input, out bool IsCompleted, out List<object> Result)
            {
                Info.Map.CursorPosition = Info.ActiveSquad.Position;
                Info.Map.CursorPositionVisible = Info.ActiveSquad.Position;

                Squad TargetSquad = null;
                //Movement initialisation.
                Vector3 StartPosition = Info.ActiveSquad.Position;
                float DistanceMax = 99999;
                //Select the nearest enemy as a target.
                for (int P = 0; P < Info.Map.ListPlayer.Count; P++)
                {
                    //If the player is from the same team as the current player or is dead, skip it.
                    if (Info.Map.ListPlayer[P].TeamIndex == Info.Map.ListPlayer[Info.Map.ActivePlayerIndex].TeamIndex
                        || !Info.Map.ListPlayer[P].IsAlive)
                        continue;
                    for (int U = 0; U < Info.Map.ListPlayer[P].ListSquad.Count; U++)
                    {
                        if (Info.Map.ListPlayer[P].ListSquad[U].CurrentLeader == null)
                            continue;

                        float Distance = (Math.Abs(Info.Map.ListPlayer[P].ListSquad[U].X - Info.ActiveSquad.X) + Math.Abs(Info.Map.ListPlayer[P].ListSquad[U].Y - Info.ActiveSquad.Y));
                        if (Distance < DistanceMax)
                        {
                            DistanceMax = Distance;
                            TargetSquad = Info.Map.ListPlayer[P].ListSquad[U];
                        }
                    }
                }

                if (TargetSquad != null && MoveTowardOtherPlatform(TargetSquad))
                {
                    Result = new List<object>();
                    IsCompleted = true;
                    return;
                }

                DistanceMax = 99999;
                List<MovementAlgorithmTile> ListMVChoice = Info.Map.GetMVChoiceForWholeSquad(Info.ActiveSquad);
                int FinalMV = 0;
                //If for some reason, there's no target on to move at, don't move.
                if (TargetSquad != null)
                {
                    //Remove everything that is closer then DistanceMax.
                    for (int M = 0; M < ListMVChoice.Count; M++)
                    {
                        Vector3 ChoiceWorldPosition = Info.Map.GetCenterWorldPosition(ListMVChoice[M]);
                        float Distance = Math.Abs(ChoiceWorldPosition.X - TargetSquad.X) + Math.Abs(ChoiceWorldPosition.Y - TargetSquad.Y);
                        //Remove MV choices if they are not at the furthest distance and if there is at least 1 MV(protection against bugs)
                        if (Distance < DistanceMax && ListMVChoice.Count > 1)
                        {
                            DistanceMax = Distance;
                            FinalMV = M;
                        }
                    }

                    if (DistanceMax < Math.Abs(Info.ActiveSquad.X - TargetSquad.X) + Math.Abs(Info.ActiveSquad.Y - TargetSquad.Y))
                    {
                        //Prepare the Cursor to move.
                        Info.Map.CursorPosition = Info.Map.GetCenterWorldPosition(ListMVChoice[FinalMV]);
                        Info.Map.CursorPositionVisible = Info.Map.CursorPosition;
                        //Move the Unit to the target position;
                        Info.ActiveSquad.SetPosition(Info.Map.CursorPosition);

                        Info.Map.FinalizeMovement(Info.ActiveSquad, (int)ListMVChoice[FinalMV].MovementCost, new List<Vector3>());
                    }
                    else
                    {
                        Info.Map.FinalizeMovement(Info.ActiveSquad, 1, new List<Vector3>());
                    }
                }
                else
                {
                    Info.Map.FinalizeMovement(Info.ActiveSquad, 1, new List<Vector3>());
                }

                Info.Map.MovementAnimation.Add(Info.ActiveSquad, StartPosition, Info.Map.GetTerrain(Info.ActiveSquad.Position).WorldPosition);
                SendMovement(StartPosition);

                Result = new List<object>();
                IsCompleted = true;
            }

            /// <summary>
            /// Going straight toward an enemy doesn't lead to a teleporter.
            /// </summary>
            private bool MoveTowardOtherPlatform(Squad TargetSquad)
            {
                if (Info.Map.GetMapAtPosition(TargetSquad.Position) == Info.Map.GetMapAtPosition(Info.ActiveSquad.Position))
                {
                    return false;
                }

                List<MovementAlgorithmTile> ListPath = Info.Map.GetMVChoicesTowardPoint(Info.ActiveSquad, TargetSquad.Position, false);
                if (ListPath.Count < 2 || !IsPath(ListPath))
                {
                    return false;
                }

                Vector3 StartPosition = Info.ActiveSquad.Position;
                MovementAlgorithmTile FinalTile = ListPath[ListPath.Count - 1];
                List<Vector3> ListMVHoverPoint = new List<Vector3>(ListPath.Count);
                foreach (MovementAlgorithmTile CrossedTile in ListPath)
                {
                    ListMVHoverPoint.Add(CrossedTile.WorldPosition);
                }

                Info.Map.CursorPosition = Info.Map.GetCenterWorldPosition(FinalTile);
                Info.Map.CursorPositionVisible = Info.Map.CursorPosition;
                Info.ActiveSquad.SetPosition(Info.Map.CursorPosition);

                Info.Map.FinalizeMovement(Info.ActiveSquad, (int)FinalTile.MovementCost, ListMVHoverPoint);
                Info.Map.MovementAnimation.Add(Info.ActiveSquad, StartPosition, ListMVHoverPoint, true);
                SendMovement(StartPosition);

                return true;
            }

            /// <summary>
            /// The search gives every square it has seen when it didn't find a way.
            /// </summary>
            private bool IsPath(List<MovementAlgorithmTile> ListTile)
            {
                for (int T = 1; T < ListTile.Count; T++)
                {
                    if (ListTile[T].ParentReal != ListTile[T - 1])
                    {
                        return false;
                    }
                }

                return true;
            }

            private void SendMovement(Vector3 StartPosition)
            {
                if (Info.Map.IsServer)
                {
                    foreach (IOnlineConnection ActivePlayer in Info.Map.GameGroup.Room.ListUniqueOnlineConnection)
                    {
                        ActivePlayer.Send(new MoveUnitScriptServer(StartPosition, Info.ActiveSquad.Position));
                    }
                }
            }

            public override AIScript CopyScript()
            {
                return new MoveTowardClosestEnemy();
            }
        }
    }
}
