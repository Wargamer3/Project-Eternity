using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts on a creature, it takes someone for what they aren't. Give the spell Spell Can Be Disbelieved for the creature to see through it. Added at the
    // Spell Cast moment.
    public sealed class SpellDeceivesTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Deceives Target";

        private bool _HidesSpellUser = false;
        private bool _FriendLooksLikeFoe = false;
        private bool _SpellUserLooksLikeFriend = false;

        public SpellDeceivesTargetEffect()
            : base(Name, false)
        {
        }

        public SpellDeceivesTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HidesSpellUser = BR.ReadBoolean();
            _FriendLooksLikeFoe = BR.ReadBoolean();
            _SpellUserLooksLikeFriend = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HidesSpellUser);
            BW.Write(_FriendLooksLikeFoe);
            BW.Write(_SpellUserLooksLikeFriend);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.Deceit = new SpellDeceit(_HidesSpellUser, _FriendLooksLikeFoe, _SpellUserLooksLikeFriend);
            return "Deceives";
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellDeceivesTargetEffect NewEffect = new SpellDeceivesTargetEffect(Params);
            NewEffect._HidesSpellUser = _HidesSpellUser;
            NewEffect._FriendLooksLikeFoe = _FriendLooksLikeFoe;
            NewEffect._SpellUserLooksLikeFriend = _SpellUserLooksLikeFriend;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDeceivesTargetEffect CopyEffect = (SpellDeceivesTargetEffect)Copy;
            _HidesSpellUser = CopyEffect._HidesSpellUser;
            _FriendLooksLikeFoe = CopyEffect._FriendLooksLikeFoe;
            _SpellUserLooksLikeFriend = CopyEffect._SpellUserLooksLikeFriend;
        }

        #region Properties

        [Category("Perception")]
        [Description("True when the creature doesn't notice the spell user at all.")]
        [DefaultValue(false)]
        public bool HidesSpellUser
        {
            get
            {
                return _HidesSpellUser;
            }

            set
            {
                _HidesSpellUser = value;
            }
        }

        [Category("Perception")]
        [Description("True when it takes the nearest of its friends for a foe.")]
        [DefaultValue(false)]
        public bool FriendLooksLikeFoe
        {
            get
            {
                return _FriendLooksLikeFoe;
            }

            set
            {
                _FriendLooksLikeFoe = value;
            }
        }

        [Category("Perception")]
        [Description("True when it takes the spell user for a friend.")]
        [DefaultValue(false)]
        public bool SpellUserLooksLikeFriend
        {
            get
            {
                return _SpellUserLooksLikeFriend;
            }

            set
            {
                _SpellUserLooksLikeFriend = value;
            }
        }

        #endregion
    }
}
