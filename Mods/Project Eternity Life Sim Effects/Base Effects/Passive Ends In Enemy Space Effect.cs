using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can end its move in the space of a large enemy it tumbles through, between its legs. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveEndsInEnemySpaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Ends In Enemy Space";

        private CharacterAncestry.CharacterSizes _SmallestEnemySize = CharacterAncestry.CharacterSizes.Large;

        public PassiveEndsInEnemySpaceEffect()
            : base(Name, false)
        {
        }

        public PassiveEndsInEnemySpaceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SmallestEnemySize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_SmallestEnemySize);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.SpaceSharing.AllowTumbledEnemies(_SmallestEnemySize);
            return "Ends its moves under its enemies";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveEndsInEnemySpaceEffect NewEffect = new PassiveEndsInEnemySpaceEffect(Params);
            NewEffect._SmallestEnemySize = _SmallestEnemySize;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveEndsInEnemySpaceEffect CopyEffect = (PassiveEndsInEnemySpaceEffect)Copy;
            _SmallestEnemySize = CopyEffect._SmallestEnemySize;
        }

        #region Properties

        [Category("Space")]
        [Description("The smallest enemy.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Large)]
        public CharacterAncestry.CharacterSizes SmallestEnemySize
        {
            get
            {
                return _SmallestEnemySize;
            }

            set
            {
                _SmallestEnemySize = value;
            }
        }

        #endregion
    }
}
