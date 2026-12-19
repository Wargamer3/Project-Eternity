using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StanceStrengthDefenseEffect : ActionEffect
    {
        private string _StancePath = "";
        private int _CircumstanceArmor = 1;

        public StanceStrengthDefenseEffect()
            : base("Stance Strength Defense")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new DefenseRules(_StancePath, _CircumstanceArmor);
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
            BW.Write(_CircumstanceArmor);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new StanceStrengthDefenseEffect { _StancePath = BR.ReadString(), _CircumstanceArmor = BR.ReadInt32() };
        }

        private sealed class DefenseRules : EncounterManeuver
        {
            private readonly string StancePath;
            private readonly int CircumstanceArmor;

            public DefenseRules(string StancePath, int CircumstanceArmor)
                : base(false)
            {
                this.StancePath = StancePath;
                this.CircumstanceArmor = CircumstanceArmor;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return Character.Combat.IsInStance(StancePath);
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return false;
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Character.Combat.StanceDefenseArmor = Math.Max(Character.Combat.StanceDefenseArmor, CircumstanceArmor);
                Character.Combat.StanceResistanceFloor = Math.Max(Character.Combat.StanceResistanceFloor, Character.STR);
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" gains ").AddNumber("+" + CircumstanceArmor).AddText(" circumstance AC and raises their stance resistance to at least their Strength modifier until their next turn."));
            }
        }

        #region Properties

        [Category("Stance")]
        [Description("Capability path for the stance whose resistance can be raised.")]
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

        [Category("Defense")]
        [Description("Circumstance bonus to Armor Class until the start of the next turn.")]
        [DefaultValue(1)]
        public int CircumstanceArmor
        {
            get
            {
                return _CircumstanceArmor;
            }
            set
            {
                _CircumstanceArmor = value;
            }
        }

        #endregion
    }
}
