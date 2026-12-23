using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterEscapeEffect : ActionEffect
    {
        public enum CheckTypes { Unarmed, Acrobatics, Athletics }

        private CheckTypes _Check;
        private string _UnarmedAttackPath = "";
        private string _CooldownKey = "";
        private Weapon UnarmedAttack;
        private string LoadedAttackPath;

        public EncounterEscapeEffect()
            : base("Encounter Escape")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            if (!string.IsNullOrWhiteSpace(_UnarmedAttackPath) && _UnarmedAttackPath != LoadedAttackPath)
            {
                UnarmedAttack = new Weapon(_UnarmedAttackPath, null);
                UnarmedAttack.EnsureTraits();
                LoadedAttackPath = _UnarmedAttackPath;
            }

            return new EscapeRules(_Check, _CooldownKey, UnarmedAttack);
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
            BW.Write(Convert.ToByte(_Check));
            BW.Write(_UnarmedAttackPath);
            BW.Write(_CooldownKey);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterEscapeEffect { _Check = (CheckTypes)BR.ReadByte(), _UnarmedAttackPath = BR.ReadString(), _CooldownKey = BR.ReadString() };
        }

        private sealed class EscapeRules : EncounterManeuver
        {
            private readonly CheckTypes Check;
            private readonly string CooldownKey;
            private readonly Weapon UnarmedAttack;

            internal EscapeRules(CheckTypes Check, string CooldownKey, Weapon UnarmedAttack)
                : base(true, true, false, true, ManeuverMotion.Escape)
            {
                this.Check = Check;
                this.CooldownKey = CooldownKey;
                this.UnarmedAttack = UnarmedAttack;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return (Character.Combat.Grabbed || Character.Combat.GetEscapableCondition() != null) && !Character.Combat.HasEncounterCooldown(CooldownKey);
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                if (Target == Character)
                {
                    return Character.Combat.GetEscapableCondition() != null;
                }
                return Character.Combat.IsHeldBy(Target);
            }

            // A spell can free the creature from anything but the spells of a higher rank.
            private static bool EscapesFreely(PlayerCharacter Character, ActiveCondition Binding)
            {
                foreach (ActiveCondition HeldCondition in Character.Combat.Conditions)
                {
                    if (!BattleCondition.Listed(HeldCondition.Flag, ConditionRules.EscapesFreelyFlag))
                    {
                        continue;
                    }

                    // A condition kept in a save no longer knows its spell: it frees the creature from everything but spells.
                    bool IsBoundBySpell = Binding != null && Binding.OriginSpell != null;
                    if (!IsBoundBySpell || (HeldCondition.OriginSpell != null && Binding.OriginSpell.CastRank <= HeldCondition.OriginSpell.CastRank))
                    {
                        return true;
                    }
                }

                return false;
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int Penalty = PracticeMath.MapPenalty(Character.Combat.StrikesThisTurn);
                ActiveCondition Binding = null;
                int DC;
                if (Target == Character)
                {
                    Binding = Character.Combat.GetEscapableCondition();
                    if (Binding == null)
                    {
                        return;
                    }
                    DC = Binding.EscapeDifficulty;
                }
                else
                {
                    DC = 10 + Target.Combat.GetAthleticsModifier() - Target.Combat.CircumstancePenalty("Athletics") + Target.Combat.GetStanceEscapeDifficultyBonus();
                }
                StrikeDegree Degree = LifeSimCombatOperations.RollCheck(Character, GetCheckKind(), GetCheckSkillName(), Natural, GetCheckModifier(Character), Penalty, DC);
                if (EscapesFreely(Character, Binding))
                {
                    Degree = StrikeDegree.Success;
                }

                Character.Combat.StrikesThisTurn++;
                if (Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success)
                {
                    if (Binding != null)
                    {
                        Character.Combat.EndCondition(Binding);
                    }
                    else
                    {
                        Character.Combat.ReleaseGrapple(Target);
                    }
                    if (Degree == StrikeDegree.CriticalSuccess)
                    {
                        Character.Combat.GrantStride(5);
                    }
                }
                else if (Degree == StrikeDegree.CriticalFailure)
                {
                    Character.Combat.StartEncounterCooldown(CooldownKey, 1);
                }
                string Obstacle = Target.Name;
                if (Binding != null)
                {
                    Obstacle = Binding.Name;
                }
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Escape").AddText(" against " + Obstacle + ": ").AddDegree(Degree).AddText("."));
            }

            // Escaping with an unarmed attack rolls an attack; with Acrobatics or Athletics, a skill check.
            private CheckEvent.CheckKinds GetCheckKind()
            {
                if (Check == CheckTypes.Unarmed)
                {
                    return CheckEvent.CheckKinds.Attack;
                }

                return CheckEvent.CheckKinds.Skill;
            }

            private string GetCheckSkillName()
            {
                if (Check == CheckTypes.Unarmed)
                {
                    return "";
                }

                return Check.ToString();
            }

            private int GetCheckModifier(PlayerCharacter Character)
            {
                switch (Check)
                {
                    case CheckTypes.Acrobatics:
                        return Character.Combat.GetAcrobaticsModifier() - Character.Combat.CircumstancePenalty("Acrobatics");

                    case CheckTypes.Athletics:
                        return Character.Combat.GetAthleticsModifier() - Character.Combat.CircumstancePenalty("Athletics");

                    default:
                        return PracticeMath.AttackBonus(Character, UnarmedAttack) - Character.Combat.StatusPenalty("Attack") - Character.Combat.CircumstancePenalty("Attack");
                }
            }
        }

        #region Properties

        [Category("Escape")]
        [Description("Attack or skill modifier used for this Escape option.")]
        [DefaultValue(CheckTypes.Unarmed)]
        public CheckTypes Check
        {
            get
            {
                return _Check;
            }
            set
            {
                _Check = value;
            }
        }

        [Category("Escape")]
        [Description("Unarmed weapon asset used to calculate the default Escape modifier.")]
        [DefaultValue("")]
        public string UnarmedAttackPath
        {
            get
            {
                return _UnarmedAttackPath;
            }
            set
            {
                _UnarmedAttackPath = value;
            }
        }

        [Category("Escape")]
        [Description("Shared identifier that prevents any Escape option from being repeated on a critical failure.")]
        [DefaultValue("")]
        public string CooldownKey
        {
            get
            {
                return _CooldownKey;
            }
            set
            {
                _CooldownKey = value;
            }
        }

        #endregion
    }
}
