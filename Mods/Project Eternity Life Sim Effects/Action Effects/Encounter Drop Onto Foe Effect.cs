using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character falls on purpose onto a foe under it: it takes the damage of the fall, and the foe attempts a Reflex save against its class DC.
    public sealed class EncounterDropOntoFoeEffect : ActionEffect
    {
        private int _HorizontalFeet = 10;
        private int _HeightFeetPerLevel = 5;

        public EncounterDropOntoFoeEffect()
            : base("Encounter Drop Onto Foe")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver().CanUse(ManeuverUser);
        }

        private EncounterManeuver CreateManeuver()
        {
            return new DropOntoFoeManeuver(_HorizontalFeet, _HeightFeetPerLevel);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
        }

        // The AI doesn't throw itself down.
        public override bool PreviewForAI()
        {
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_HorizontalFeet);
            BW.Write(_HeightFeetPerLevel);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EncounterDropOntoFoeEffect LoadedEffect = new EncounterDropOntoFoeEffect();
            LoadedEffect._HorizontalFeet = BR.ReadInt32();
            LoadedEffect._HeightFeetPerLevel = BR.ReadInt32();

            return LoadedEffect;
        }

        #region Properties

        [Category("Fall")]
        [Description("How far to the side of the character the foe can be.")]
        [DefaultValue(10)]
        public int HorizontalFeet
        {
            get
            {
                return _HorizontalFeet;
            }
            set
            {
                _HorizontalFeet = value;
            }
        }

        [Category("Fall")]
        [Description("How high over the foe the character can fall from, for each of its levels.")]
        [DefaultValue(5)]
        public int HeightFeetPerLevel
        {
            get
            {
                return _HeightFeetPerLevel;
            }
            set
            {
                _HeightFeetPerLevel = value;
            }
        }

        #endregion
    }
}
