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
        const double PerceptionIntervalSeconds = 0.25;
        double PerceptionCooldown;
        MapInfo LastPerceivedArea;

        internal PhysicsManager BodyPhysics { get; set; }
        internal MapInfo ResidentChunk { get; set; }
        PhysicsManager Physics
        {
            get
            {
                if (BodyPhysics != null)
                {
                    return BodyPhysics;
                }
                else
 if (SharedMapContex == null)
                    {
                        return null;
                    }
                    else
                    {
                        return SharedMapContex.Physics;
                    }
            }
        }

        internal bool PhysicsDriven => !IgnoreTownSolids && Physics != null && Physics.Drives(this);

        private void InitAI()
        {
            if (AIProfile != null)
            {
                HashSet<string> UniqueBehaviors = new HashSet<string>();
                foreach (Personality ActivePersonality in AIProfile.ListPersonality)
                {
                    ListPersonality.Add(ActivePersonality.Copy());
                }

                foreach (CharacterBehaviorSet ActiveBehaviorSet in AIProfile.ListBehaviorSets)
                {
                    foreach (LifeSimBehavior LoadedBehavior in ActiveBehaviorSet.ListBehaviors)
                    {
                        if (!UniqueBehaviors.Add(LoadedBehavior.BehaviorName))
                        {
                            throw new InvalidDataException("AI profile includes a behavior more than once: " + LoadedBehavior.BehaviorName);
                        }

                        LifeSimBehavior ActiveBehavior = (LifeSimBehavior)LoadedBehavior.Copy();

                        if (!DicBehaviorsByGoal.ContainsKey(ActiveBehavior.GoalName))
                        {
                            DicBehaviorsByGoal.Add(ActiveBehavior.GoalName, new List<AIBehavior>());
                        }

                        ActiveBehavior.Init(SharedMapContex);

                        DicBehaviorsByGoal[ActiveBehavior.GoalName].Add(ActiveBehavior);
                    }
                }
            }

            else
            {
                DefaultAI.ApplyDefaults(this);
            }
        }

        static bool IsLocomoting(List<AutomatedAction> Steps)
        {
            if (Steps == null || Steps.Count == 0)
            {
                return false;
            }

            return Steps[0] is FollowPath || Steps[0] is DriveLegAction;
        }

        public void RemoveControl()
        {
            if (DungeonMind != null)
            {
                DungeonMind.ChangeControl();
            }
            if (Physics != null)
            {
                Physics.Release(this);
            }

            SharedMapContex.User = null;
            AIControlled = true;

            AIObjective Top = TopObjective();
            if (Top != null)
            {
                ResumeSteps(Top);
            }
        }

        public void TakeControl(PlayerOverseer NewUser)
        {
            if (DungeonMind != null)
            {
                DungeonMind.ChangeControl();
            }
            ReleaseFurnitureReservations();
            SharedMapContex.User = NewUser;
            AIControlled = false;
            ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            if (Physics != null && DungeonMind == null)
            {
                Physics.Adopt(this);
            }
        }

        public void AddBehavior(AIBehavior NewBehavior)
        {
            List<AIBehavior> ListBehaviors;
            if (!DicBehaviorsByGoal.TryGetValue(NewBehavior.GoalName, out ListBehaviors))
            {
                ListBehaviors = new List<AIBehavior>();
                DicBehaviorsByGoal.Add(NewBehavior.GoalName, ListBehaviors);
            }

            ListBehaviors.Add(NewBehavior);
        }

        public bool HasAnyBehavior()
        {
            foreach (List<AIBehavior> ListActiveBehaviors in DicBehaviorsByGoal.Values)
            {
                if (ListActiveBehaviors.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasBehavior(string BehaviorName)
        {
            return BehaviorCount(BehaviorName) > 0;
        }

        public int BehaviorCount(string BehaviorName)
        {
            int Count = 0;
            foreach (List<AIBehavior> ListActiveBehaviors in DicBehaviorsByGoal.Values)
            {
                foreach (AIBehavior ActiveBehavior in ListActiveBehaviors)
                {
                    if (ActiveBehavior.BehaviorName == BehaviorName)
                    {
                        Count++;
                    }
                }
            }

            return Count;
        }

        public void AddMapKnowledge(MapInfo mapInfo)
        {
            Belief.LearnArea(mapInfo);
            foreach (ChunkHop Link in mapInfo.ListLink)
            {
                Belief.LearnLink(Link);
            }
        }

        public void SeedBelief()
        {
            MapInfo Here = SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            Belief.LearnArea(Here);
            if (!CopyLinksFromWorld)
            {
                return;
            }

            foreach (ChunkHop Link in Here.ListLink)
            {
                Belief.LearnLink(Link);
            }
        }

        public void Perceive()
        {
            MapInfo Here = SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            Belief.Perceive(Here, Position, PerceptionRadius, this);
            LastPerceivedArea = Here;
            PerceptionCooldown = PerceptionIntervalSeconds;
            AccountForWhatWasSeen();
        }

        void UpdatePerception(GameTime gameTime)
        {
            MapInfo Here = SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return;
            }

            PerceptionCooldown -= gameTime.ElapsedGameTime.TotalSeconds;
            if (Here == LastPerceivedArea && PerceptionCooldown > 0)
            {
                return;
            }

            Belief.Perceive(Here, Position, PerceptionRadius, this);
            LastPerceivedArea = Here;
            PerceptionCooldown = PerceptionIntervalSeconds;
            if (AIControlled)
            {
                AccountForWhatWasSeen();
            }
        }

        public bool IsCarrying(string Name)
        {
            return RootInventoryContainer.ContainsTagged(Name);
        }

        public bool ConsumeCarried(string Name)
        {
            ItemInfo Found;
            if (RootInventoryContainer.TryFindTagged(Name, out Found))
            {
                return RootInventoryContainer.ConsumeItem(Found);
            }

            return false;
        }

        public List<ChunkHop> GoToLocation(string LocationName)
        {
            MapInfo Start = SharedMapContex.CurrentMapInfo;
            if (Start == null || Belief == null)
            {
                return new List<ChunkHop>();
            }

            string DestinationName = LocationName;
            BelievedObject KnownObject = Belief.FindObject(LocationName);
            if (KnownObject != null && KnownObject.Chunk != null && KnownObject.Chunk.MapMapContainer != null)
            {
                DestinationName = KnownObject.Chunk.MapMapContainer.AreaName;
            }

            return new InterMapMovementAlgorithm().FindHops(Start, DestinationName, Belief);
        }

        public List<AutomatedAction> GetPlanForGoal(string Goal)
        {
            List<AutomatedAction> ListAction = new List<AutomatedAction>();
            foreach (AIBehavior ActiveBehavior in DicBehaviorsByGoal[Goal])
            {
                ActiveBehavior.UpdatePrecondition(null, SharedMapContex.RootMapContainer);
                if (ActiveBehavior.EligibilityWeight > 0)
                {
                    ListAction.AddRange(ActiveBehavior.GetAIExecutionPlan(SharedMapContex.RootMapContainer));
                }
            }

            return ListAction;
        }

        public void SetObjective(string ObjectiveName, object ObjectiveValue)
        {
            if (!DicObjectiveByName.ContainsKey(ObjectiveName))
            {
                DicObjectiveByName.Add(ObjectiveName, ObjectiveValue);
            }
            else
            {
                DicObjectiveByName[ObjectiveName] = ObjectiveValue;
            }
        }

        public void ClearObjective(string ObjectiveName)
        {
            DicObjectiveByName.Remove(ObjectiveName);
        }

        public object GetObjective(string ObjectiveName)
        {
            object ReturnValue;

            if (DicObjectiveByName.TryGetValue(ObjectiveName, out ReturnValue))
            {
                return ReturnValue;
            }
            else
            {
                return null;
            }
        }

        public void GoToLocation(string LocationName, NavMapGameManager Map)
        {
            GoToLocation(LocationName);
        }

    }
}
