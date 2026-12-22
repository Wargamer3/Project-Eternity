using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands beside a wall or another upright surface, within the distance of its space, as a creature a vine can crush against it
    // (WallContact). At the Spell Target Check moment.
    public sealed class OpponentBesideWallRequirement : LifeSimRequirement
    {
        private int _Feet = 5;

        public OpponentBesideWallRequirement()
            : this(null)
        {
        }

        public OpponentBesideWallRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Beside Wall", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivatePassive()
        {
            return WallContact.IsBesideWall(Params.BattleContext.Fight, Params.BattleContext.Opponent, _Feet);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentBesideWallRequirement NewRequirement = new OpponentBesideWallRequirement(Params);

            NewRequirement._Feet = _Feet;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentBesideWallRequirement CopyRequirement = (OpponentBesideWallRequirement)Copy;

            _Feet = CopyRequirement._Feet;
        }

        #region Properties

        [Category("Opponent")]
        [Description("How far from the opponent's space the surface can be.")]
        [DefaultValue(5)]
        public int Feet
        {
            get
            {
                return _Feet;
            }
            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
