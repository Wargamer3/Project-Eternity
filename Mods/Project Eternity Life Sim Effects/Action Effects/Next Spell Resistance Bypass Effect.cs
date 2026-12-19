using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class NextSpellResistanceBypassEffect : ActionEffect
    {
        private string _SpellTraitPath = "";
        private string _DamageType = "Physical";

        public NextSpellResistanceBypassEffect()
            : base("Next Spell Resistance Bypass")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new PrepareBypass(_SpellTraitPath, _DamageType);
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
            BW.Write(_SpellTraitPath);
            BW.Write(_DamageType);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new NextSpellResistanceBypassEffect { _SpellTraitPath = BR.ReadString(), _DamageType = BR.ReadString() };
        }

        private sealed class PrepareBypass : EncounterManeuver
        {
            private readonly string SpellTraitPath;
            private readonly string DamageType;

            public PrepareBypass(string SpellTraitPath, string DamageType)
                : base(false)
            {
                this.SpellTraitPath = SpellTraitPath;
                this.DamageType = DamageType;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !string.IsNullOrWhiteSpace(SpellTraitPath);
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return false;
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Character.Combat.PrepareSpellResistanceBypass(new LevelResistanceBypass(SpellTraitPath, DamageType, Character.Level));
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" prepares to bypass " + DamageType.ToLowerInvariant() + " resistance with the next spell."));
            }
        }

        private sealed class LevelResistanceBypass : SpellResistanceBypass
        {
            private readonly string DamageType;
            private readonly int Amount;

            public LevelResistanceBypass(string SpellTraitPath, string DamageType, int Amount)
                : base(SpellTraitPath)
            {
                this.DamageType = DamageType;
                this.Amount = Amount;
            }

            public override int GetAmount(string DamageType)
            {
                if (AppliesToDamageType(this.DamageType, DamageType))
                {
                    return Amount;
                }

                return 0;
            }

            private static bool AppliesToDamageType(string Filter, string DamageType)
            {
                if (string.IsNullOrEmpty(Filter) || string.Equals(Filter, DamageType, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                return string.Equals(Filter, "Physical", StringComparison.OrdinalIgnoreCase)
                    && (string.Equals(DamageType, "Bludgeoning", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(DamageType, "Piercing", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(DamageType, "Slashing", StringComparison.OrdinalIgnoreCase));
            }
        }

        #region Properties

        [Category("Spell")]
        [Description("Spell trait required on the next cast, relative to Life Sim/Traits and without the extension.")]
        [DefaultValue("")]
        public string SpellTraitPath
        {
            get
            {
                return _SpellTraitPath;
            }
            set
            {
                _SpellTraitPath = value;
            }
        }

        [Category("Damage")]
        [Description("Damage type or group whose resistance is reduced by the character's level. Physical includes bludgeoning, piercing, and slashing.")]
        [DefaultValue("Physical")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        #endregion
    }
}
