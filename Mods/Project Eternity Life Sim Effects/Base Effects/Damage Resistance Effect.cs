using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character resists the damage it is about to take, by an amount, one of its attribute modifiers and a part of its level. Added at the Would Take Damage moment, where
    // the requirements say which damage, as that of an undead creature.
    public sealed class DamageResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Damage Resistance";

        private string _DamageTypes = "All";
        private int _Amount = 3;
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.CON;
        private int _LevelsPerPoint = 0;

        public DamageResistanceEffect()
            : base(Name, false)
        {
        }

        public DamageResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _LevelsPerPoint = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write((byte)_Attribute);
            BW.Write(_LevelsPerPoint);
        }

        public override bool CanActivate()
        {
            return true;
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Defender = Params.BattleContext.Self;
            int Resistance = _Amount + Defender.GetAttributeModifier(_Attribute);
            if (_LevelsPerPoint > 0)
            {
                Resistance += Defender.Level / _LevelsPerPoint;
            }

            Params.DamageContext.Reactions.ListProtection.Add(new DamageProtection(Defender, _DamageTypes, Resistance));
            return "Resistance " + Resistance + " to " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            DamageResistanceEffect NewEffect = new DamageResistanceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._Attribute = _Attribute;
            NewEffect._LevelsPerPoint = _LevelsPerPoint;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DamageResistanceEffect CopyEffect = (DamageResistanceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _Attribute = CopyEffect._Attribute;
            _LevelsPerPoint = CopyEffect._LevelsPerPoint;
        }

        #region Properties

        [Category("Resistance")]
        [Description("Damage types resisted, separated by |, such as Physical or All.")]
        [DefaultValue("All")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Resistance")]
        [Description("Amount the attribute modifier is added to.")]
        [DefaultValue(3)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [Category("Resistance")]
        [Description("Attribute of the character whose modifier is added to the amount.")]
        [DefaultValue(PlayerCharacter.CharacterStats.CON)]
        public PlayerCharacter.CharacterStats Attribute
        {
            get
            {
                return _Attribute;
            }
            set
            {
                _Attribute = value;
            }
        }

        [Category("Resistance")]
        [Description("How many levels of the character add 1 to the amount: 2 for half its level. 0 when its level does not count.")]
        [DefaultValue(0)]
        public int LevelsPerPoint
        {
            get
            {
                return _LevelsPerPoint;
            }
            set
            {
                _LevelsPerPoint = value;
            }
        }

        #endregion
    }
}
