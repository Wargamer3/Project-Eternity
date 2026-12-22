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
                    return new TripRules(_TripTraitPath, _FlankingTripTraitPath);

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

        private sealed class TripRules : EncounterManeuver
        {
            private readonly string TripTraitPath;
            private readonly string FlankingTripTraitPath;

            internal TripRules(string TripTraitPath, string FlankingTripTraitPath)
                : base(true)
            {
                this.TripTraitPath = TripTraitPath;
                this.FlankingTripTraitPath = FlankingTripTraitPath;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                if (!AthleticsManeuverRules.IsWithinSizeLimit(Character, Target))
                {
                    return false;
                }
                if (GetTripWeapon(Fight, Character, Target) != null)
                {
                    return true;
                }

                float Reach = PracticeMath.ToUnits(5f + Character.Combat.ReachBonusFeet);
                return AthleticsManeuverRules.HasFreeHand(Fight, Character) && CombatFrame.Distance(Character, Target) <= Reach;
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Weapon Weapon = GetTripWeapon(Fight, Character, Target);
                int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, Weapon);

                Character.Combat.StrikesThisTurn++;
                int DC = Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetManeuverDC(Target, "Reflex"));
                int Bonus = AthleticsManeuverRules.GetAthleticsModifier(Character, Weapon);
                StrikeDegree Degree = LifeSimCombatOperations.RollCheck(Character, CheckEvent.CheckKinds.Skill, "Athletics", Natural, Bonus, Penalty, DC);
                if (Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success)
                {
                    Target.Combat.Prone = true;
                    if (Degree == StrikeDegree.CriticalSuccess)
                    {
                        LifeSimCombatOperations.ApplyDamage(Target, "Bludgeoning", RandomHelper.Next(6) + 1);
                    }
                }
                else if (Degree == StrikeDegree.CriticalFailure)
                {
                    Character.Combat.Prone = true;
                }
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Trip").AddText(": ").AddDegree(Degree).AddText("."));
            }

            private Weapon GetTripWeapon(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                foreach (Weapon StanceWeapon in Character.Combat.GetStanceWeapons())
                {
                    if (CanTripWith(Fight, Character, Target, StanceWeapon))
                    {
                        return StanceWeapon;
                    }
                }

                Weapon Equipped = Character.Combat.CurrentWeapon();
                if (CanTripWith(Fight, Character, Target, Equipped))
                {
                    return Equipped;
                }
                return null;
            }

            private bool CanTripWith(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon Weapon)
            {
                if (Weapon == null || Weapon.WeaponType != Weapon.WeaponTypes.Melee)
                {
                    return false;
                }

                float Reach = PracticeMath.WeaponReach(Weapon) + PracticeMath.ToUnits(Character.Combat.ReachBonusFeet);
                if (CombatFrame.Distance(Character, Target) > Reach)
                {
                    return false;
                }

                Weapon.EnsureTraits();
                if (Weapon.HasTraitAsset(TripTraitPath))
                {
                    return true;
                }

                return Weapon.HasTraitAsset(FlankingTripTraitPath) && Fight.IsFlanked(Target, Character);
            }
        }

        private sealed class FeintRules : EncounterManeuver
        {
            private readonly string DeceptionProficiency;

            internal FeintRules(string DeceptionProficiency)
                : base(true)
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
                Weapon Weapon = Character.Combat.CurrentWeapon();
                CombatStance Stance = Character.Combat.GetActiveStance();
                if (Stance != null)
                {
                    Weapon StanceWeapon = Stance.GetStrikeWeapon(Character);
                    if (StanceWeapon != null)
                    {
                        Weapon = StanceWeapon;
                    }
                }

                float Reach = PracticeMath.ToUnits(5f);
                if (Weapon != null && Weapon.WeaponType == Weapon.WeaponTypes.Melee)
                {
                    Reach = Math.Max(Reach, PracticeMath.WeaponReach(Weapon));
                }
                return CombatFrame.Distance(Character, Target) <= Reach + PracticeMath.ToUnits(Character.Combat.ReachBonusFeet);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int Bonus = GetDeceptionModifier(Character) + Character.Combat.GetStanceFeintBonus() + Character.ActiveSpells.GetSkillBonus("Deception");
                int Penalty = Math.Max(Character.Combat.StatusPenalty("CHA"), Character.Combat.StatusPenalty("Deception")) + Character.Combat.CircumstancePenalty("Deception");
                int DC = Target.Combat.GetPerceptionDC();
                StrikeDegree Degree = LifeSimCombatOperations.RollCheck(Character, CheckEvent.CheckKinds.Skill, "Deception", Natural, Bonus, Penalty, DC);
                switch (Degree)
                {
                    case StrikeDegree.CriticalSuccess:
                        Target.Combat.GrantStrikeOpening(Character, Character, 2, false, null);
                        break;

                    case StrikeDegree.Success:
                        Target.Combat.GrantStrikeOpening(Character, Character, 1, true, null);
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
                : base(false, false, true)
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
