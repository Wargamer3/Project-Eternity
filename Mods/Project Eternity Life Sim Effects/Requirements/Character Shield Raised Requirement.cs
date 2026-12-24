using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has its shield raised, one it holds or one of a spell, or while it has not.
    public sealed class CharacterShieldRaisedRequirement : LifeSimRequirement
    {
        private bool _BlocksMagic = false;
        private bool _Excluded = false;

        public CharacterShieldRaisedRequirement()
            : this(null)
        {
        }

        public CharacterShieldRaisedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Shield Raised", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BlocksMagic = BR.ReadBoolean();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_BlocksMagic);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            CharacterCombat OwnCombat = Params.BattleContext.Self.Combat;
            bool IsRaised = OwnCombat.RaisedShield;
            if (_BlocksMagic)
            {
                IsRaised = IsRaised && OwnCombat.RaisedShieldSpell != null && OwnCombat.RaisedShieldSpell.Shield.BlocksMagicalDamage;
            }

            return IsRaised != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterShieldRaisedRequirement NewRequirement = new CharacterShieldRaisedRequirement(Params);
            NewRequirement._BlocksMagic = _BlocksMagic;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterShieldRaisedRequirement CopyRequirement = (CharacterShieldRaisedRequirement)Copy;
            _BlocksMagic = CopyRequirement._BlocksMagic;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Character")]
        [Description("Only for the shield of a spell that blocks the damage of magic too, as a shield of force.")]
        [DefaultValue(false)]
        public bool BlocksMagic
        {
            get
            {
                return _BlocksMagic;
            }
            set
            {
                _BlocksMagic = value;
            }
        }

        [Category("Character")]
        [Description("Valid while the character has no such shield raised instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
