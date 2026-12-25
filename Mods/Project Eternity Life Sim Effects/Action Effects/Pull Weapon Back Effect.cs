using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character pulls the weapon with the trait it threw or lost back to its hand from where it lies, as one on a tether.
    public sealed class PullWeaponBackEffect : ActionEffect
    {
        public const string Name = "Pull Weapon Back";

        private string _WeaponTraitPath = "";
        private int _RangeFeet = 120;

        public PullWeaponBackEffect()
            : base(Name)
        {
        }

        private PullBackRules CreateRules()
        {
            return new PullBackRules(_WeaponTraitPath, _RangeFeet);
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
            BW.Write(_WeaponTraitPath);
            BW.Write(_RangeFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new PullWeaponBackEffect { _WeaponTraitPath = BR.ReadString(), _RangeFeet = BR.ReadInt32() };
        }

        private sealed class PullBackRules : EncounterWeaponAction
        {
            private readonly string WeaponTraitPath;

            public PullBackRules(string WeaponTraitPath, int RangeFeet)
                : base(Targets.Ground, null, RangeFeet)
            {
                this.WeaponTraitPath = WeaponTraitPath;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Vector3 DropPosition = CombatFrame.PointForCreature(Character, Selection.Drop.Position, Selection.DropChunk);
                return Selection.Drop.LastHolder == Character && (WeaponTraitPath.Length == 0 || Selection.Weapon.HasTraitAsset(WeaponTraitPath))
                    && AthleticsManeuverRules.CountFreeHands(Fight, Character) >= Selection.Weapon.GetRequiredHandCount()
                    && Vector3.Distance(Character.Position, DropPosition) <= PracticeMath.ToUnits(GroundReachFeet);
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                if (Encounter.PickUpDroppedWeapon(Character, Selection))
                {
                    Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" pulls ").AddAction(Selection.Weapon.Name).AddText(" back."));
                }
            }
        }

        #region Properties

        [Category("Weapon Action")]
        [Description("Path of the trait the weapon needs, relative to Life Sim/Traits, without the file extension. Empty for any weapon.")]
        [DefaultValue("")]
        public string WeaponTraitPath
        {
            get
            {
                return _WeaponTraitPath;
            }
            set
            {
                _WeaponTraitPath = value;
            }
        }

        [Category("Weapon Action")]
        [Description("How far the weapon can lie, in feet.")]
        [DefaultValue(120)]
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
