using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the character is in the stance, changes its Armor Class, its defense against forced movement and its Speed, as Mountain Stance does.
    public sealed class PassiveStanceCombatModifiersEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Combat Modifiers";

        private string _StancePath = "";
        private int _AdditionalItemArmor;
        private int _ArmorDexterityCap = -1;
        private int _ForcedMovementDefenseBonus;
        private int _SpeedPenaltyFeet;

        public PassiveStanceCombatModifiersEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceCombatModifiersEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StancePath = BR.ReadString();
            _AdditionalItemArmor = BR.ReadInt32();
            _ArmorDexterityCap = BR.ReadInt32();
            _ForcedMovementDefenseBonus = BR.ReadInt32();
            _SpeedPenaltyFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StancePath);
            BW.Write(_AdditionalItemArmor);
            BW.Write(_ArmorDexterityCap);
            BW.Write(_ForcedMovementDefenseBonus);
            BW.Write(_SpeedPenaltyFeet);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Combat.IsInStance(_StancePath);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.StanceItemArmor = Math.Max(TraitOwner.Combat.StanceItemArmor, _AdditionalItemArmor);
            TraitOwner.Combat.StanceForcedMovementDefenseBonus = Math.Max(TraitOwner.Combat.StanceForcedMovementDefenseBonus, _ForcedMovementDefenseBonus);
            TraitOwner.Combat.StanceSpeedPenaltyFeet = Math.Max(TraitOwner.Combat.StanceSpeedPenaltyFeet, _SpeedPenaltyFeet);
            if (_ArmorDexterityCap >= 0)
            {
                TraitOwner.Combat.CapStanceArmorDexterity(_StancePath, _ArmorDexterityCap);
            }

            return "Stance combat modifiers";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceCombatModifiersEffect NewEffect = new PassiveStanceCombatModifiersEffect(Params);

            NewEffect._StancePath = _StancePath;
            NewEffect._AdditionalItemArmor = _AdditionalItemArmor;
            NewEffect._ArmorDexterityCap = _ArmorDexterityCap;
            NewEffect._ForcedMovementDefenseBonus = _ForcedMovementDefenseBonus;
            NewEffect._SpeedPenaltyFeet = _SpeedPenaltyFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceCombatModifiersEffect CopyEffect = (PassiveStanceCombatModifiersEffect)Copy;

            _StancePath = CopyEffect._StancePath;
            _AdditionalItemArmor = CopyEffect._AdditionalItemArmor;
            _ArmorDexterityCap = CopyEffect._ArmorDexterityCap;
            _ForcedMovementDefenseBonus = CopyEffect._ForcedMovementDefenseBonus;
            _SpeedPenaltyFeet = CopyEffect._SpeedPenaltyFeet;
        }

        #region Properties

        [Category("Stance")]
        [Description("Capability path of the stance that gives this bonus, relative to Life Sim/Capabilities and without the extension.")]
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

        [Category("Armor Class")]
        [Description("Additional item bonus added to the character’s armor item bonus while in the stance.")]
        [DefaultValue(0)]
        public int AdditionalItemArmor
        {
            get
            {
                return _AdditionalItemArmor;
            }

            set
            {
                _AdditionalItemArmor = value;
            }
        }

        [Category("Armor Class")]
        [Description("Maximum Dexterity modifier added to AC while in the stance. Use -1 to keep the current cap.")]
        [DefaultValue(-1)]
        public int ArmorDexterityCap
        {
            get
            {
                return _ArmorDexterityCap;
            }

            set
            {
                _ArmorDexterityCap = value;
            }
        }

        [Category("Defense")]
        [Description("Circumstance bonus to defenses against Trip, Shove, Reposition, and other forced movement while in the stance.")]
        [DefaultValue(0)]
        public int ForcedMovementDefenseBonus
        {
            get
            {
                return _ForcedMovementDefenseBonus;
            }

            set
            {
                _ForcedMovementDefenseBonus = value;
            }
        }

        [Category("Speed")]
        [Description("Amount in feet to reduce the character’s Speed while in the stance.")]
        [DefaultValue(0)]
        public int SpeedPenaltyFeet
        {
            get
            {
                return _SpeedPenaltyFeet;
            }

            set
            {
                _SpeedPenaltyFeet = value;
            }
        }

        #endregion
    }
}
