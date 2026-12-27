using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The melee weapons and unarmed attacks of the character can Trip the enemy whose space it shares. It can also end its moves in the space of a prone enemy that is
    // large enough. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveTripsInSharedSpaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Trips In Shared Space";

        private CharacterAncestry.CharacterSizes _SmallestProneSize = CharacterAncestry.CharacterSizes.Large;

        public PassiveTripsInSharedSpaceEffect()
            : base(Name, false)
        {
        }

        public PassiveTripsInSharedSpaceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SmallestProneSize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_SmallestProneSize);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.SpaceSharing.AllowProneEnemies(_SmallestProneSize);
            Combat.SpaceSharing.TripsSharers = true;
            return "Trips the enemies whose space it shares";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTripsInSharedSpaceEffect NewEffect = new PassiveTripsInSharedSpaceEffect(Params);
            NewEffect._SmallestProneSize = _SmallestProneSize;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTripsInSharedSpaceEffect CopyEffect = (PassiveTripsInSharedSpaceEffect)Copy;
            _SmallestProneSize = CopyEffect._SmallestProneSize;
        }

        #region Properties

        [Category("Shared Space")]
        [Description("The smallest size of the prone enemies whose space it can end its moves in.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Large)]
        public CharacterAncestry.CharacterSizes SmallestProneSize
        {
            get
            {
                return _SmallestProneSize;
            }

            set
            {
                _SmallestProneSize = value;
            }
        }

        #endregion
    }
}
