using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterDisplacementEffect : ActionEffect
    {
        private bool _PushAway;
        private string _WeaponTraitPath = "";

        public EncounterDisplacementEffect()
            : base("Encounter Displacement")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new DisplacementRules(_PushAway, _WeaponTraitPath);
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
            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_PushAway);
            BW.Write(_WeaponTraitPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterDisplacementEffect { _PushAway = BR.ReadBoolean(), _WeaponTraitPath = BR.ReadString() };
        }

        internal sealed class DisplacementRules : EncounterManeuver
        {
            private readonly bool PushAway;
            private readonly string WeaponTraitPath;

            public DisplacementRules(bool PushAway, string WeaponTraitPath)
                : base(true, true, false, false, GetMotion(PushAway))
            {
                this.PushAway = PushAway;
                this.WeaponTraitPath = WeaponTraitPath;
            }

            private static ManeuverMotion GetMotion(bool PushAway)
            {
                if (PushAway)
                {
                    return ManeuverMotion.Shove;
                }

                return ManeuverMotion.Reposition;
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
                if ((!PushAway && Target.Combat.IsHeldBy(Character)) || GetManeuverWeapon(Character, Target) != null)
                {
                    return true;
                }
                return AthleticsManeuverRules.HasFreeHand(Fight, Character) && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, null);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                ApplyGrantedCheck(Fight, Character, Target, Natural, 0);
            }

            // The maneuver made as an attack, with its multiple attack penalty, and the bonus something grants it, as a Shove an ally's cry grants after a critical hit.
            public void ApplyGrantedCheck(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural, int ExtraBonus)
            {
                Weapon ManeuverWeapon = GetManeuverWeapon(Character, Target);
                int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, ManeuverWeapon);
                Character.Combat.StrikesThisTurn++;
                ApplyAthleticsCheck(Fight, Character, Target, ManeuverWeapon, Natural, Penalty, ExtraBonus);
            }

            // A maneuver granted with the hands full, against a creature just struck in reach: only the size limit counts.
            public bool CanTargetWithHandsFull(PlayerCharacter Character, PlayerCharacter Target)
            {
                return AthleticsManeuverRules.IsWithinSizeLimit(Character, Target);
            }

            internal void ApplySubordinateCheck(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural, int Penalty)
            {
                ApplyAthleticsCheck(Fight, Character, Target, GetManeuverWeapon(Character, Target), Natural, Penalty, 0);
            }

            private void ApplyAthleticsCheck(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon ManeuverWeapon, int Natural, int Penalty, int ExtraBonus)
            {
                string ManeuverName = "Reposition";
                if (PushAway)
                {
                    ManeuverName = "Shove";
                }

                if (ManeuverWeapon == null)
                {
                    WeaponGrip.FreeHand(Character);
                }

                int DC = Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetManeuverDC(Target, "Fortitude", ManeuverName));
                int Bonus = AthleticsManeuverRules.GetAthleticsModifier(Character, ManeuverWeapon) + ExtraBonus;
                StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Athletics", Natural, Bonus, Penalty, DC);
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(ManeuverName).AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
                AthleticsManeuverRules.OfferTouch(Fight, Character, Target, ManeuverWeapon, Degree);

                OverworldEncounter Encounter = Character.Combat.CombatEncounter;
                if (Degree == StrikeDegree.CriticalFailure)
                {
                    if (PushAway)
                    {
                        Character.Combat.Prone = true;
                    }
                    else
                    {
                        Encounter.OfferCombatDisplacement(Target, Character, PracticeMath.ToUnits(5f), OverworldEncounter.GetMeleeReachUnits(Target, Character, null));
                    }
                }
                else if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
                {
                    int Steps = 1;
                    if (Degree == StrikeDegree.CriticalSuccess)
                    {
                        Steps = 2;
                    }
                    if (PushAway)
                    {
                        bool Critical = Degree == StrikeDegree.CriticalSuccess;
                        LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
                        LifeSimShovePushContext PushContext = Params.ShovePushContext;
                        PushContext.CriticalSuccess = Critical;
                        PushContext.ExtraSteps = 0;
                        PushContext.PushResult = null;
                        foreach (BaseAutomaticSkill TraitSkill in Character.GetTraitSkills())
                        {
                            Params.BattleContext.Self = Character;
                            Params.BattleContext.Opponent = Target;
                            Params.BattleContext.Roll = null;
                            Params.BattleContext.Fight = Fight;
                            TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.BeforeShovePushRequirementName);
                        }

                        Steps += PushContext.ExtraSteps;
                        Encounter.PushCombatant(Character, Target, Steps, PracticeMath.ToUnits(5f), Critical, new ShovePushSkills(Character));
                    }
                    else
                    {
                        float Reach = OverworldEncounter.GetMeleeReachUnits(Character, Target, ManeuverWeapon);
                        Encounter.OfferCombatDisplacement(Character, Target, PracticeMath.ToUnits(5f * Steps), Reach);
                    }
                }
            }

            private Weapon GetManeuverWeapon(PlayerCharacter Character, PlayerCharacter Target)
            {
                if (string.IsNullOrEmpty(WeaponTraitPath))
                {
                    return null;
                }

                foreach (Weapon DisplacingAttack in AthleticsManeuverRules.GetManeuverWeapons(Character))
                {
                    if (CanDisplaceWithWeapon(Character, Target, DisplacingAttack))
                    {
                        return DisplacingAttack;
                    }
                }

                return null;
            }

            private bool CanDisplaceWithWeapon(PlayerCharacter Character, PlayerCharacter Target, Weapon Weapon)
            {
                return Weapon.WeaponType == Weapon.WeaponTypes.Melee && Weapon.HasTraitAsset(WeaponTraitPath)
                    && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, Weapon);
            }
        }

        #region Properties

        [Category("Forced Movement")]
        [Description("Push the target directly away and offer a follow-up Stride. Clear this to let the chooser move the target within reach.")]
        [DefaultValue(false)]
        public bool PushAway
        {
            get
            {
                return _PushAway;
            }
            set
            {
                _PushAway = value;
            }
        }

        [Category("Forced Movement")]
        [Description("Trait asset path that lets a melee weapon perform this maneuver without a free hand.")]
        [DefaultValue("")]
        public string WeaponTraitPath
        {
            get
            {
                return _WeaponTraitPath;
            }
            set
            {
                _WeaponTraitPath = value;
            }
        }

        #endregion
    }
}
