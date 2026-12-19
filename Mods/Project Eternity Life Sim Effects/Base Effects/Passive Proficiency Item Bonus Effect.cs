using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives an item bonus to a proficiency of the character.
    public sealed class PassiveProficiencyItemBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Proficiency Item Bonus";

        private string _Proficiency = "";
        private byte _Amount;

        public PassiveProficiencyItemBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveProficiencyItemBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Proficiency = BR.ReadString();
            _Amount = BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Proficiency);
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.RaiseProficiencyItemBonus(_Proficiency, _Amount);

            return _Proficiency + " item bonus +" + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveProficiencyItemBonusEffect NewEffect = new PassiveProficiencyItemBonusEffect(Params);

            NewEffect._Proficiency = _Proficiency;
            NewEffect._Amount = _Amount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveProficiencyItemBonusEffect CopyEffect = (PassiveProficiencyItemBonusEffect)Copy;

            _Proficiency = CopyEffect._Proficiency;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Proficiency")]
        [Description("Relative path of the proficiency this bonus applies to.")]
        [DefaultValue("")]
        public string Proficiency
        {
            get
            {
                return _Proficiency;
            }
            set
            {
                _Proficiency = value;
            }
        }

        [Category("Proficiency")]
        [Description("Item bonus to checks with the selected proficiency. The highest item bonus applies.")]
        [DefaultValue(typeof(byte), "0")]
        public byte Amount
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

        #endregion
    }
}
