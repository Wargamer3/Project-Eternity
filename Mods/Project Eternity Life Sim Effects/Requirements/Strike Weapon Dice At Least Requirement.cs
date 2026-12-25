using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the weapon of the Strike deals at least this many of its own damage dice, as one with a greater striking rune, which has three.
    public sealed class StrikeWeaponDiceAtLeastRequirement : LifeSimRequirement
    {
        private int _DiceCount = 3;

        public StrikeWeaponDiceAtLeastRequirement()
            : this(null)
        {
        }

        public StrikeWeaponDiceAtLeastRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Dice At Least", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.WeaponDiceCount >= _DiceCount;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponDiceAtLeastRequirement NewRequirement = new StrikeWeaponDiceAtLeastRequirement(Params);
            NewRequirement._DiceCount = _DiceCount;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponDiceAtLeastRequirement CopyRequirement = (StrikeWeaponDiceAtLeastRequirement)Copy;
            _DiceCount = CopyRequirement._DiceCount;
        }

        #region Properties

        [Category("Strike")]
        [Description("The number of dice, without those other effects add.")]
        [DefaultValue(3)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        #endregion
    }
}
