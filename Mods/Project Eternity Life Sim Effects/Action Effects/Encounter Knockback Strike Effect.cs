using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterKnockbackStrikeEffect : ActionEffect
    {
        private string _ShoveWeaponTraitPath = "";

        public EncounterKnockbackStrikeEffect()
            : base("Encounter Knockback Strike")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new KnockbackStrikeRules(_ShoveWeaponTraitPath);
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
            BW.Write(_ShoveWeaponTraitPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterKnockbackStrikeEffect { _ShoveWeaponTraitPath = BR.ReadString() };
        }

        private sealed class KnockbackStrikeRules : EncounterManeuver
        {
            private readonly EncounterDisplacementEffect.DisplacementRules Shove;

            public KnockbackStrikeRules(string ShoveWeaponTraitPath)
                : base(true)
            {
                Shove = new EncounterDisplacementEffect.DisplacementRules(true, ShoveWeaponTraitPath);
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && UnarmedStrikeActionEffect.GetManeuverAttack(Character) != null;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, UnarmedStrikeActionEffect.GetManeuverAttack(Character));
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Weapon Attack = UnarmedStrikeActionEffect.GetManeuverAttack(Character);
                EncounterStrike KnockbackStrike = Fight.Strikes.StartSubordinateStrike(Character, Target, Attack, Natural, "Knockback Strike", null, false, false);
                if (KnockbackStrike != null)
                {
                    Fight.StartSequence(new KnockbackStrikeShove(Fight, KnockbackStrike, Shove), Character);
                }
            }
        }

        // The Shove a Knockback Strike makes once it has hit.
        private sealed class KnockbackStrikeShove : EncounterSequence
        {
            private readonly Skirmish Fight;
            private readonly EncounterStrike KnockbackStrike;
            private readonly EncounterDisplacementEffect.DisplacementRules Shove;

            public KnockbackStrikeShove(Skirmish Fight, EncounterStrike KnockbackStrike, EncounterDisplacementEffect.DisplacementRules Shove)
            {
                this.Fight = Fight;
                this.KnockbackStrike = KnockbackStrike;
                this.Shove = Shove;
            }

            public override void PlayStages()
            {
                if (!KnockbackStrike.IsComplete)
                {
                    return;
                }

                IsComplete = true;
                PlayerCharacter Character = KnockbackStrike.Context.Attacker;
                PlayerCharacter Target = KnockbackStrike.Context.Target;
                StrikeRoll Roll = KnockbackStrike.Context.Roll;
                if (!Roll.Hit || Target.CurrentHP <= 0)
                {
                    return;
                }

                if (!Shove.CanUse(Character) || !Shove.CanTarget(Fight, Character, Target))
                {
                    Fight.ReportOutcome(new CombatLogLine().AddAction("Shove").AddText(" unavailable from this position or grip."));
                    return;
                }

                // The Shove lies under the Strike that made it in the logs.
                Fight.StartFollowUp();
                Shove.ApplySubordinateCheck(Fight, Character, Target, RandomHelper.Next(20) + 1, Roll.UntypedPenalty);
                Fight.EndFollowUp();
            }
        }

        #region Properties

        [Category("Knockback Strike")]
        [Description("Trait asset path that allows a melee weapon to satisfy the follow-up Shove's requirements.")]
        [DefaultValue("")]
        public string ShoveWeaponTraitPath
        {
            get
            {
                return _ShoveWeaponTraitPath;
            }
            set
            {
                _ShoveWeaponTraitPath = value;
            }
        }

        #endregion
    }
}
