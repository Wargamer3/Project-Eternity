using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterManeuverEffect : ActionEffect
    {
        public enum Maneuvers { Trip, Feint, Stand }

        private Maneuvers _Maneuver;
        private string _TripTraitPath = "";
        private string _FlankingTripTraitPath = "";
        private string _DeceptionProficiency = "";

        public EncounterManeuverEffect()
            : base("Encounter Maneuver")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            switch (_Maneuver)
            {
                case Maneuvers.Trip:
                    return new TripManeuver(_TripTraitPath, _FlankingTripTraitPath);

                case Maneuvers.Feint:
                    return new FeintRules(_DeceptionProficiency);

                default:
                    return new StandRules();
            }
        }

        /// <summary>
        /// A basic action can be used as part of an activity, so the encounter says what it costs now.
        /// </summary>
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            return Encounter != null && ManeuverUser.Combat.ActionsLeft >= Encounter.GetActionCost(ManeuverUser, Capability) && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, CreateManeuver(), Encounter.GetActionCost(ManeuverUser, Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            Params.AIActionPreview.StandsUp = _Maneuver == Maneuvers.Stand;
            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Maneuver));
            BW.Write(_TripTraitPath);
            BW.Write(_FlankingTripTraitPath);
            BW.Write(_DeceptionProficiency);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EncounterManeuverEffect LoadedEffect = new EncounterManeuverEffect();
            LoadedEffect._Maneuver = (Maneuvers)BR.ReadByte();
            LoadedEffect._TripTraitPath = BR.ReadString();
            LoadedEffect._FlankingTripTraitPath = BR.ReadString();
            LoadedEffect._DeceptionProficiency = BR.ReadString();

            return LoadedEffect;
        }

        private sealed class FeintRules : EncounterManeuver
        {
            private readonly string DeceptionProficiency;

            internal FeintRules(string DeceptionProficiency)
                : base(true, false, false, false, ManeuverMotion.Feint)
            {
                this.DeceptionProficiency = DeceptionProficiency;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return IsTrained(Character) || Character.ActiveSpells.UsesSkillUntrained("Deception");
            }

            private bool IsTrained(PlayerCharacter Character)
            {
                return Character.DicProficiencyLevelByName.TryGetValue(DeceptionProficiency, out ProficiencyLink Deception) && Deception.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained;
            }

            // An untrained creature a spell lets Feint adds its level instead of a proficiency bonus.
            private int GetDeceptionModifier(PlayerCharacter Character)
            {
                if (IsTrained(Character))
                {
                    return Character.DicProficiencyLevelByName[DeceptionProficiency].GetValue(Character);
                }

                return Character.CHA + Character.Level;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetReachUnits(Character, Target, MeleeReach.GetFeet(Character));
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int Bonus = GetDeceptionModifier(Character) + Character.Combat.GetStanceFeintBonus() + Character.ActiveSpells.GetSkillBonus("Deception");
                int Penalty = Math.Max(Character.Combat.StatusPenalty("CHA"), Character.Combat.StatusPenalty("Deception")) + Character.Combat.CircumstancePenalty("Deception");
                int DC = Target.Combat.GetPerceptionDC();
                StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Deception", Natural, Bonus, Penalty, DC);
                switch (Degree)
                {
                    case StrikeDegree.CriticalSuccess:
                        Target.Combat.GrantStrikeOpening(Character, Character, 2, false, null);
                        Target.Animation.Flinch();
                        break;

                    case StrikeDegree.Success:
                        Target.Combat.GrantStrikeOpening(Character, Character, 1, true, null);
                        Target.Animation.Flinch();
                        break;

                    case StrikeDegree.CriticalFailure:
                        Character.Combat.GrantStrikeOpening(Target, Character, 2, false, null);
                        break;
                }

                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Feint").AddText(": ").AddDegree(Degree).AddText("."));
            }
        }

        private sealed class StandRules : EncounterManeuver
        {
            internal StandRules()
                : base(false, false, true, false, ManeuverMotion.StandUp)
            {
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return Character.Combat.Prone && !Character.Combat.Grabbed;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return false;
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Character.Combat.Prone = false;
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" stands."));
            }
        }

        #region Properties

        [Category("Maneuver")]
        [Description("Encounter maneuver this capability performs.")]
        [DefaultValue(Maneuvers.Trip)]
        public Maneuvers Maneuver
        {
            get
            {
                return _Maneuver;
            }
            set
            {
                _Maneuver = value;
            }
        }

        [Category("Trip")]
        [Description("Trait asset path that lets a melee weapon perform Trip.")]
        [DefaultValue("")]
        public string TripTraitPath
        {
            get
            {
                return _TripTraitPath;
            }
            set
            {
                _TripTraitPath = value;
            }
        }

        [Category("Trip")]
        [Description("Trait asset path that lets a melee weapon perform Trip against a target its wielder is flanking.")]
        [DefaultValue("")]
        public string FlankingTripTraitPath
        {
            get
            {
                return _FlankingTripTraitPath;
            }
            set
            {
                _FlankingTripTraitPath = value;
            }
        }

        [Category("Feint")]
        [Description("Proficiency used for the trained Feint check.")]
        [DefaultValue("")]
        public string DeceptionProficiency
        {
            get
            {
                return _DeceptionProficiency;
            }
            set
            {
                _DeceptionProficiency = value;
            }
        }

        #endregion
    }
}
