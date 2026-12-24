using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class FormLockEffect : ActionEffect
    {
        public FormLockEffect()
            : base("Form Lock")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new FormLockRules();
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
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new FormLockEffect();
        }

        private sealed class FormLockRules : EncounterManeuver
        {
            private const string ImmunityKey = "Form Lock";
            private const int ImmunityHours = 24;

            internal FormLockRules()
                : base(true)
            {
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return Target.Combat.IsHeldBy(Character) && Target.BattleForm.HasForm() && !Target.Combat.HasTemporaryImmunity(ImmunityKey);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int Modifier = AthleticsManeuverRules.GetAthleticsModifier(Character, null);
                int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, null);
                ActiveSpell FormSpell = Target.BattleForm.GetFormSpell();
                int Difficulty = FormSpell.DifficultyClass;
                if (Difficulty <= 0)
                {
                    Difficulty = CounteractRules.GetLevelDifficulty(FormSpell.SpellUser.Level);
                }

                StrikeDegree Degree = LifeSimCombatOperations.RollCheck(Character, CheckEvent.CheckKinds.Skill, "Athletics", Natural, Modifier, Penalty, Difficulty);
                int Rank = PracticeMath.CantripRank(Character.Level);
                string FormName = FormSpell.CastSpell.Name;
                Character.Combat.CountAttack(Target);
                Target.Combat.SetTemporaryImmunity(ImmunityKey, ImmunityHours);
                Fight.LastDegree = Degree;

                if (CounteractRules.Counteracts(Degree, Rank, FormSpell.CastRank))
                {
                    FormSpell.SpellUser.ActiveSpells.EndForCreature(FormSpell, Target);
                    Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" counteracts ").AddCombatant(Target).AddText("'s ").AddAction(FormName).AddText(": ").AddDegree(Degree).AddText("."));
                }
                else
                {
                    Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" fails to counteract ").AddCombatant(Target).AddText("'s ").AddAction(FormName).AddText(": ").AddDegree(Degree).AddText("."));
                }
            }
        }
    }
}
