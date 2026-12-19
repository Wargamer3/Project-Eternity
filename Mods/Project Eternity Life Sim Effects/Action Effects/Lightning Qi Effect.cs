using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LightningQiEffect : ActionEffect
    {
        private string _CastingSource = "";
        private string _CooldownKey = "";
        private string _DiscountedTraitPaths = "";

        public LightningQiEffect()
            : base("Lightning Qi")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            List<string> ListDiscountedTraitPath = new List<string>(_DiscountedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

            return new LightningQiPreparation(_CastingSource, _CooldownKey, ListDiscountedTraitPath);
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
            BW.Write(_CastingSource);
            BW.Write(_CooldownKey);
            BW.Write(_DiscountedTraitPaths);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new LightningQiEffect { _CastingSource = BR.ReadString(), _CooldownKey = BR.ReadString(), _DiscountedTraitPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Spell")]
        [Description("Focus casting source the character needs to use this ability.")]
        [DefaultValue("")]
        public string CastingSource
        {
            get
            {
                return _CastingSource;
            }
            set
            {
                _CastingSource = value;
            }
        }

        [Category("Frequency")]
        [Description("Cooldown key shared by copies that use the same once-per-ten-minutes ability.")]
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

        [Category("Spell")]
        [Description("Trait paths separated by |, relative to Life Sim/Traits and without the extension. The next capability that has all of them and costs two actions or more costs one fewer action.")]
        [DefaultValue("")]
        public string DiscountedTraitPaths
        {
            get
            {
                return _DiscountedTraitPaths;
            }
            set
            {
                _DiscountedTraitPaths = value;
            }
        }

        #endregion
    }

    internal sealed class LightningQiPreparation : EncounterManeuver
    {
        private const int CooldownRounds = 100;
        private const double CooldownHours = 10d / 60d;
        private readonly string CastingSource;
        private readonly string CooldownKey;
        private readonly List<string> ListDiscountedTraitPath;

        internal LightningQiPreparation(string CastingSource, string CooldownKey, List<string> ListDiscountedTraitPath)
            : base(false)
        {
            this.CastingSource = CastingSource;
            this.CooldownKey = CooldownKey;
            this.ListDiscountedTraitPath = ListDiscountedTraitPath;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !string.IsNullOrWhiteSpace(CastingSource) && !string.IsNullOrWhiteSpace(CooldownKey)
                && Character.Combat.HasSpellcastingSource(CastingSource) && !Character.Combat.HasAbilityCooldown(CooldownKey);
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return false;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Character.Combat.StartAbilityCooldown(CooldownKey, CooldownRounds, CooldownHours);
            Character.Combat.PrepareCapabilityActionDiscount(ListDiscountedTraitPath, 1);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Lightning Qi").AddText(". The next eligible qi spell costs one fewer action."));
        }
    }
}
