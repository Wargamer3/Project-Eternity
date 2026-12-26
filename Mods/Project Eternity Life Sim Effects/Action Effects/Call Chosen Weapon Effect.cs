using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The character says the name of the weapon it chose, which leaves the ground where it lies for its hand. A weapon someone holds doesn't come.
    /// </summary>
    public sealed class CallChosenWeaponEffect : ActionEffect
    {
        public const string Name = "Call Chosen Weapon";

        private string _ChoiceName = "";
        private int _RangeFeet = 5280;

        public CallChosenWeaponEffect()
            : base(Name)
        {
        }

        private CallRules CreateRules()
        {
            return new CallRules(_ChoiceName, _RangeFeet);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, CreateRules());
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, CreateRules());
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAIWeaponAction(Params, CreateRules());
        }

        public override bool PreviewForAI()
        {
            EncounterWeaponActionAI.PreviewAIWeaponInHand(Params, CreateRules());
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_RangeFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            CallChosenWeaponEffect NewEffect = new CallChosenWeaponEffect();
            NewEffect._ChoiceName = BR.ReadString();
            NewEffect._RangeFeet = BR.ReadInt32();
            return NewEffect;
        }

        private sealed class CallRules : EncounterWeaponAction
        {
            private readonly string ChoiceName;

            public CallRules(string ChoiceName, int RangeFeet)
                : base(Targets.Ground, null, RangeFeet)
            {
                this.ChoiceName = ChoiceName;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !string.IsNullOrEmpty(Character.GetLevelUpSelection(ChoiceName));
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Vector3 DropPosition = CombatFrame.PointForCreature(Character, Selection.Drop.Position, Selection.DropChunk);
                return Selection.Weapon.GetBaseWeaponPath() == Character.GetLevelUpSelection(ChoiceName)
                    && AthleticsManeuverRules.CountFreeHands(Fight, Character) >= Selection.Weapon.GetRequiredHandCount()
                    && Vector3.Distance(Character.Position, DropPosition) <= PracticeMath.ToUnits(GroundReachFeet);
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                if (Encounter.PickUpDroppedWeapon(Character, Selection))
                {
                    Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" calls ").AddAction(Selection.Weapon.Name).AddText(" back to hand."));
                }
            }
        }

        #region Properties

        [Category("Weapon")]
        [Description("The name of the choice of the base weapon that comes.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Weapon")]
        [Description("How far the weapon comes from, in feet.")]
        [DefaultValue(5280)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        #endregion
    }
}
