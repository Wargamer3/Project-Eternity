using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the damage die of the weapon has at most this many faces, once its size changed for the Strike. What a fatal critical hit adds to it doesn't count.
    public sealed class StrikeWeaponDieAtMostRequirement : LifeSimRequirement
    {
        private int _DieFaces = 6;

        public StrikeWeaponDieAtMostRequirement()
            : this(null)
        {
        }

        public StrikeWeaponDieAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Die At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DieFaces = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DieFaces);
        }

        public override bool CanActivatePassive()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (Roll.DiceFacesBeforeFatal > 0)
            {
                return Roll.DiceFacesBeforeFatal <= _DieFaces;
            }

            return Roll.DiceFaces <= _DieFaces;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponDieAtMostRequirement NewRequirement = new StrikeWeaponDieAtMostRequirement(Params);

            NewRequirement._DieFaces = _DieFaces;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponDieAtMostRequirement CopyRequirement = (StrikeWeaponDieAtMostRequirement)Copy;

            _DieFaces = CopyRequirement._DieFaces;
        }

        #region Properties

        [Category("Strike")]
        [Description("Highest number of faces of the damage die.")]
        [DefaultValue(6)]
        public int DieFaces
        {
            get
            {
                return _DieFaces;
            }
            set
            {
                _DieFaces = value;
            }
        }

        #endregion
    }
}
