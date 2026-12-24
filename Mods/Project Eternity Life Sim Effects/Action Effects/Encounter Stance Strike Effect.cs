using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterStanceStrikeEffect : ActionEffect
    {
        private string _StancePath = "";
        private string _DamageTraitPath = "";
        private bool _KnockProne;
        private Trait DamageTrait;

        public EncounterStanceStrikeEffect()
            : base("Encounter Stance Strike")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            if (DamageTrait == null && !string.IsNullOrEmpty(_DamageTraitPath))
            {
                DamageTrait = new Trait(_DamageTraitPath);
            }

            return new StanceStrikeRules(_StancePath, DamageTrait, _KnockProne);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;

            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(), Capability.ActionCost));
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
            BW.Write(_StancePath);
            BW.Write(_DamageTraitPath);
            BW.Write(_KnockProne);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterStanceStrikeEffect { _StancePath = BR.ReadString(), _DamageTraitPath = BR.ReadString(), _KnockProne = BR.ReadBoolean() };
        }

        private sealed class StanceStrikeRules : EncounterManeuver
        {
            private readonly string StancePath;
            private readonly StrikeAugmentation Augmentation;
            private readonly bool KnockProne;

            public StanceStrikeRules(string StancePath, Trait DamageTrait, bool KnockProne)
                : base(true)
            {
                this.StancePath = StancePath;
                this.KnockProne = KnockProne;
                if (DamageTrait != null)
                {
                    Augmentation = new StrikeAugmentation(0, null, DamageTrait);
                }
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && Character.Combat.IsInStance(StancePath) && GetStanceAttack(Character) != null;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return CanUse(Character) && Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, GetStanceAttack(Character));
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Weapon Attack = GetStanceAttack(Character);
                EncounterStrike StanceStrike = Fight.Strikes.StartSubordinateStrike(Character, Target, Attack, Natural, Attack.Name, Augmentation, false);
                if (KnockProne && StanceStrike != null)
                {
                    Fight.StartSequence(new StanceStrikeKnockdown(Fight, StanceStrike), Character);
                }
            }

            private Weapon GetStanceAttack(PlayerCharacter Character)
            {
                return Character.Combat.GetStanceStrikeWeapon(StancePath);
            }
        }

        // The fall of a target hit by a stance Strike that knocks prone.
        private sealed class StanceStrikeKnockdown : EncounterSequence
        {
            private readonly Skirmish Fight;
            private readonly EncounterStrike StanceStrike;

            public StanceStrikeKnockdown(Skirmish Fight, EncounterStrike StanceStrike)
            {
                this.Fight = Fight;
                this.StanceStrike = StanceStrike;
            }

            public override void PlayStages()
            {
                if (!StanceStrike.IsComplete)
                {
                    return;
                }

                IsComplete = true;
                if (StanceStrike.Context.Roll.Hit)
                {
                    PlayerCharacter Target = StanceStrike.Context.Target;
                    Target.Combat.KnockProne(StanceStrike.Context.Attacker);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" falls ").AddCondition("prone").AddText("."));
                }
            }
        }

        #region Properties

        [Category("Stance Strike")]
        [Description("Capability path of the stance required for this Strike. The Strike uses that stance's weapon.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        [Category("Stance Strike")]
        [Description("Optional trait whose damage effects apply only to this Strike.")]
        [DefaultValue("")]
        public string DamageTraitPath
        {
            get
            {
                return _DamageTraitPath;
            }
            set
            {
                _DamageTraitPath = value;
                DamageTrait = null;
            }
        }

        [Category("Stance Strike")]
        [Description("Knock the target prone when the Strike hits.")]
        [DefaultValue(false)]
        public bool KnockProne
        {
            get
            {
                return _KnockProne;
            }
            set
            {
                _KnockProne = value;
            }
        }

        #endregion
    }
}
