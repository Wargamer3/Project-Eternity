using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A guard on duty who sees someone the town looks for runs up to them and stops them.
    /// </summary>
    public sealed class ApprehendBehavior : LifeSimBehavior
    {
        private const string ApprehendGoalName = "Apprehend";
        private const string ApprehendBehaviorName = "Apprehend";
        private const float HaltMeters = 2.2f;
        private const float StandMeters = 1.3f;
        // Above everything else a resident does.
        private const int ApprehendWeight = 500;
        private const double StaySeconds = .5d;

        private readonly PursuedPlace SuspectPlace;
        private string _HaltLines = string.Empty;
        private string _StatBlocks = string.Empty;

        public ApprehendBehavior()
            : base(ApprehendGoalName, ApprehendBehaviorName)
        {
            SuspectPlace = new PursuedPlace();
        }

        public override AIBehavior Copy()
        {
            ApprehendBehavior Clone = new ApprehendBehavior();
            CopyTo(Clone);
            Clone._HaltLines = _HaltLines;
            Clone._StatBlocks = _StatBlocks;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_HaltLines);
            BW.Write(_StatBlocks);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _HaltLines = BR.ReadString();
            _StatBlocks = BR.ReadString();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Guard = Params.Owner;
            PlayerCharacter Suspect = GuardRules.GetWantedPerson(Guard);
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            if (Suspect == null)
            {
                return ListStep;
            }

            if (GuardRules.GetDistance(Guard, Suspect) <= PracticeMath.UnitsPerMeter * HaltMeters)
            {
                ListStep.Add(new HaltStep(Guard, Suspect, _HaltLines));
                return ListStep;
            }

            if (!CharacterJourney.AppendTravelSteps(Guard, Suspect.SharedMapContex.CurrentMapInfo, GetStandPoint(Guard, Suspect), ListStep, null, null, false))
            {
                ListStep.Clear();
                ListStep.Add(new WaitAction(Guard, StaySeconds));
                return ListStep;
            }

            SuspectPlace.NotePlan(Suspect);
            foreach (AutomatedAction TravelStep in ListStep)
            {
                TravelStep.Hurry();
            }

            return StanceSequence.Splice(Guard.Movement.CurrentPose, ListStep);
        }

        public override bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            PlayerCharacter Guard = Params.Owner;
            PlayerCharacter Suspect = GuardRules.GetWantedPerson(Guard);
            if (Suspect == null || GuardRules.GetDistance(Guard, Suspect) <= PracticeMath.UnitsPerMeter * HaltMeters || !SuspectPlace.NeedsNewPlan(Guard, Suspect))
            {
                return false;
            }

            Point = ChunkOrigin.Rebase(GetStandPoint(Guard, Suspect), Suspect.SharedMapContex.CurrentMapInfo, Guard.SharedMapContex.CurrentMapInfo);
            return true;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            PlayerCharacter Guard = Params.Owner;
            if (!GuardRules.IsGuardOnDuty(Guard))
            {
                return;
            }

            TakeArms(Guard);
            if (Guard.Combat.CombatEncounter == null && GuardRules.GetWantedPerson(Guard) != null)
            {
                EligibilityWeight = ApprehendWeight;
            }
        }

        // A guard fights like the best of the listed creatures that isn't above the characters of the players.
        private void TakeArms(PlayerCharacter Guard)
        {
            if (Guard.Combat.Creature != null || _StatBlocks.Length == 0)
            {
                return;
            }

            Guard.TakeStatBlock(new BestiaryEntry(StatBlockChoice.GetPath(_StatBlocks, StatBlockChoice.GetHighestPlayerLevel())));
        }

        // On the side the guard comes from, in the frame of the suspect.
        private static Vector3 GetStandPoint(PlayerCharacter Guard, PlayerCharacter Suspect)
        {
            Vector3 Offset = ChunkOrigin.Rebase(Guard.Position, Guard.SharedMapContex.CurrentMapInfo, Suspect.SharedMapContex.CurrentMapInfo) - Suspect.Position;
            Offset.Z = 0f;
            if (Offset.LengthSquared() < 1f)
            {
                return Suspect.Position;
            }

            return Suspect.Position + Vector3.Normalize(Offset) * PracticeMath.UnitsPerMeter * StandMeters;
        }

        #region Properties

        [Category("Arrest")]
        [Description("What the guard says to stop someone, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string HaltLines
        {
            get
            {
                return _HaltLines;
            }

            set
            {
                _HaltLines = value;
            }
        }

        [Category("Arrest")]
        [Description("The creatures under Life Sim/Bestiary a guard fights like, separated by |, from the weakest to the strongest. The strongest one that isn't above the level of the players' characters is used. Empty for the guard to fight like any resident.")]
        [DefaultValue("")]
        public string StatBlocks
        {
            get
            {
                return _StatBlocks;
            }

            set
            {
                _StatBlocks = value;
            }
        }

        #endregion
    }
}
