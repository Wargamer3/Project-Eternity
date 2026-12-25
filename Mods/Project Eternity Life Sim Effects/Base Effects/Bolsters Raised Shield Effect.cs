using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The raised shield of the character is harder by one of its attribute modifiers until it is lowered, as one that each blow of its bearer strengthens. It doesn't add up.
    // Runs at the After Strike Hit moment.
    public sealed class BolstersRaisedShieldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Bolsters Raised Shield";

        private string _AttributeName = "CHA";

        public BolstersRaisedShieldEffect()
            : base(Name, false)
        {
        }

        public BolstersRaisedShieldEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttributeName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttributeName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter ShieldBearer = Params.BattleContext.Self;
            int Amount = ShieldBearer.GetAttributeModifier(Enum.Parse<PlayerCharacter.CharacterStats>(_AttributeName));
            ShieldBlock.Bolster(ShieldBearer, Amount);
            return "Hardness +" + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            BolstersRaisedShieldEffect NewEffect = new BolstersRaisedShieldEffect(Params);
            NewEffect._AttributeName = _AttributeName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            BolstersRaisedShieldEffect CopyEffect = (BolstersRaisedShieldEffect)Copy;
            _AttributeName = CopyEffect._AttributeName;
        }

        #region Properties

        [Category("Shield")]
        [Description("The attribute, by its short name: STR, DEX, CON, INT, WIS or CHA.")]
        [DefaultValue("CHA")]
        public string AttributeName
        {
            get
            {
                return _AttributeName;
            }

            set
            {
                _AttributeName = value;
            }
        }

        #endregion
    }
}
