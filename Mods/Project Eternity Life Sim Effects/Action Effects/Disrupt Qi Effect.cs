using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class DisruptQiEffect : ActionEffect
    {
        private string _UndeadTraitPath = "";
        private string _ConstructTraitPath = "";
        private string _LivingConstructTraitPaths = "";

        public DisruptQiEffect()
            : base("Disrupt Qi")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            string[] ArrayLivingConstructTraitPath = _LivingConstructTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            return new DisruptQiRules(_UndeadTraitPath, _ConstructTraitPath, ArrayLivingConstructTraitPath);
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
            BW.Write(_UndeadTraitPath);
            BW.Write(_ConstructTraitPath);
            BW.Write(_LivingConstructTraitPaths);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new DisruptQiEffect
            {
                _UndeadTraitPath = BR.ReadString(),
                _ConstructTraitPath = BR.ReadString(),
                _LivingConstructTraitPaths = BR.ReadString(),
            };
        }

        private sealed class DisruptQiRules : EncounterManeuver
        {
            private readonly string UndeadTraitPath;
            private readonly string ConstructTraitPath;
            private readonly string[] ArrayLivingConstructTraitPath;

            internal DisruptQiRules(string UndeadTraitPath, string ConstructTraitPath, string[] ArrayLivingConstructTraitPath)
                : base(true)
            {
                this.UndeadTraitPath = UndeadTraitPath;
                this.ConstructTraitPath = ConstructTraitPath;
                this.ArrayLivingConstructTraitPath = ArrayLivingConstructTraitPath;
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
                EncounterStrike DisruptingStrike = Fight.Strikes.StartSubordinateStrike(Character, Target, Attack, Natural, "Disrupt Qi", null, false, false);
                if (DisruptingStrike != null)
                {
                    Fight.StartSequence(new DisruptQiPersistentDamage(Fight, DisruptingStrike, UndeadTraitPath, ConstructTraitPath, ArrayLivingConstructTraitPath), Character);
                }
            }
        }

        // The persistent void damage a Disrupt Qi Strike leaves on a living target it damaged.
        private sealed class DisruptQiPersistentDamage : EncounterSequence
        {
            private readonly Skirmish Fight;
            private readonly EncounterStrike DisruptingStrike;
            private readonly string UndeadTraitPath;
            private readonly string ConstructTraitPath;
            private readonly string[] ArrayLivingConstructTraitPath;

            public DisruptQiPersistentDamage(Skirmish Fight, EncounterStrike DisruptingStrike, string UndeadTraitPath, string ConstructTraitPath, string[] ArrayLivingConstructTraitPath)
            {
                this.Fight = Fight;
                this.DisruptingStrike = DisruptingStrike;
                this.UndeadTraitPath = UndeadTraitPath;
                this.ConstructTraitPath = ConstructTraitPath;
                this.ArrayLivingConstructTraitPath = ArrayLivingConstructTraitPath;
            }

            public override void PlayStages()
            {
                if (!DisruptingStrike.IsComplete)
                {
                    return;
                }

                IsComplete = true;
                PlayerCharacter Character = DisruptingStrike.Context.Attacker;
                PlayerCharacter Target = DisruptingStrike.Context.Target;
                if (DisruptingStrike.Context.Roll.DamageDealt <= 0 || Target.Combat.Dead || !IsLiving(Target) || Target.Combat.IsImmune("Void"))
                {
                    return;
                }

                int DiceCount = 2;
                if (Character.Level >= 18)
                {
                    DiceCount = 3;
                }
                DamagePacket PersistentDamage = new DamagePacket
                {
                    Count = DiceCount,
                    Faces = 6,
                    Type = "Void",
                    LinkedCondition = new RollCondition { Name = "Enfeebled" },
                };
                if (LifeSimCombatOperations.AddPersistentDamage(Target, PersistentDamage, Character))
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" takes ").AddNumber(DiceCount + "d6").AddText(" persistent void damage and is ").AddCondition("enfeebled 1").AddText(" while it lasts."));
                }
            }

            private bool IsLiving(PlayerCharacter Target)
            {
                if (Target.HasCreatureTrait(UndeadTraitPath))
                {
                    return false;
                }
                if (!Target.HasCreatureTrait(ConstructTraitPath))
                {
                    return true;
                }
                foreach (string LivingTraitPath in ArrayLivingConstructTraitPath)
                {
                    if (Target.HasCreatureTrait(LivingTraitPath))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        #region Properties

        [Category("Target")]
        [Description("Path to the trait that identifies undead creatures.")]
        [DefaultValue("")]
        public string UndeadTraitPath
        {
            get
            {
                return _UndeadTraitPath;
            }
            set
            {
                _UndeadTraitPath = value;
            }
        }

        [Category("Target")]
        [Description("Path to the trait that identifies constructs.")]
        [DefaultValue("")]
        public string ConstructTraitPath
        {
            get
            {
                return _ConstructTraitPath;
            }
            set
            {
                _ConstructTraitPath = value;
            }
        }

        [Category("Target")]
        [Description("Trait paths that identify constructs that count as living, separated by |.")]
        [DefaultValue("")]
        public string LivingConstructTraitPaths
        {
            get
            {
                return _LivingConstructTraitPaths;
            }
            set
            {
                _LivingConstructTraitPaths = value;
            }
        }

        #endregion
    }
}
