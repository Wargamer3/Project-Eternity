using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The save the character rolls again has a status bonus. Runs at the Defensive Roll moment, for a save, with a Defensive Reroll.
    public sealed class DefensiveRerollStatusBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Defensive Reroll Status Bonus";

        private int _Bonus = 1;

        public DefensiveRerollStatusBonusEffect()
            : base(Name, false)
        {
        }

        public DefensiveRerollStatusBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.DefensiveRollContext.StatusBonus = _Bonus;
            return "+" + _Bonus + " status";
        }

        protected override BaseEffect DoCopy()
        {
            DefensiveRerollStatusBonusEffect NewEffect = new DefensiveRerollStatusBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DefensiveRerollStatusBonusEffect CopyEffect = (DefensiveRerollStatusBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The status bonus to the save.")]
        [DefaultValue(1)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
