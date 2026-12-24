using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the creatures it affects have a status penalty to the rolls they make against some creatures only, as against all but the one that challenged them.
    public sealed class SpellPenaltyAgainstEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Penalty Against";

        private int _Value = 1;
        private int _ValuePerHeighten = 0;
        private string _Rolls = "Attack";
        private ActiveSpellPenaltyAgainst.Opponents _Opponent = ActiveSpellPenaltyAgainst.Opponents.SpellUserAndAllies;
        private bool _BindsSpellUser = false;
        private string _BearerMark = "";
        private string _ExemptMark = "";

        public SpellPenaltyAgainstEffect()
            : base(Name, false)
        {
        }

        public SpellPenaltyAgainstEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Value = BR.ReadInt32();
            _ValuePerHeighten = BR.ReadInt32();
            _Rolls = BR.ReadString();
            _Opponent = (ActiveSpellPenaltyAgainst.Opponents)BR.ReadByte();
            _BindsSpellUser = BR.ReadBoolean();
            _BearerMark = BR.ReadString();
            _ExemptMark = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Value);
            BW.Write(_ValuePerHeighten);
            BW.Write(_Rolls);
            BW.Write((byte)_Opponent);
            BW.Write(_BindsSpellUser);
            BW.Write(_BearerMark);
            BW.Write(_ExemptMark);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int Penalty = _Value + _ValuePerHeighten * Params.SpellCastContext.HeightenSteps;
            Params.SpellCastContext.LastingSpell.ListPenaltyAgainst.Add(new ActiveSpellPenaltyAgainst(Penalty, _Rolls, _Opponent, _BindsSpellUser, _BearerMark, _ExemptMark));
            return "-" + Penalty + " to " + _Rolls + " against some creatures";
        }

        protected override BaseEffect DoCopy()
        {
            SpellPenaltyAgainstEffect NewEffect = new SpellPenaltyAgainstEffect(Params);
            NewEffect._Value = _Value;
            NewEffect._ValuePerHeighten = _ValuePerHeighten;
            NewEffect._Rolls = _Rolls;
            NewEffect._Opponent = _Opponent;
            NewEffect._BindsSpellUser = _BindsSpellUser;
            NewEffect._BearerMark = _BearerMark;
            NewEffect._ExemptMark = _ExemptMark;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPenaltyAgainstEffect CopyEffect = (SpellPenaltyAgainstEffect)Copy;
            _Value = CopyEffect._Value;
            _ValuePerHeighten = CopyEffect._ValuePerHeighten;
            _Rolls = CopyEffect._Rolls;
            _Opponent = CopyEffect._Opponent;
            _BindsSpellUser = CopyEffect._BindsSpellUser;
            _BearerMark = CopyEffect._BearerMark;
            _ExemptMark = CopyEffect._ExemptMark;
        }

        #region Properties

        [Category("Penalty")]
        [Description("The penalty.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        [Category("Penalty")]
        [Description("Added to the penalty for each heightening of the spell.")]
        [DefaultValue(0)]
        public int ValuePerHeighten
        {
            get
            {
                return _ValuePerHeighten;
            }
            set
            {
                _ValuePerHeighten = value;
            }
        }

        [Category("Penalty")]
        [Description("The rolls it applies to, separated by commas: Attack, Damage, Skill or the name of a skill.")]
        [DefaultValue("Attack")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }
            set
            {
                _Rolls = value;
            }
        }

        [Category("Opponent")]
        [Description("Whom it applies against: the spell user and its allies, every creature but the spell user and those the spell affects, or everyone.")]
        [DefaultValue(ActiveSpellPenaltyAgainst.Opponents.SpellUserAndAllies)]
        public ActiveSpellPenaltyAgainst.Opponents Opponent
        {
            get
            {
                return _Opponent;
            }
            set
            {
                _Opponent = value;
            }
        }

        [Category("Opponent")]
        [Description("The spell user has the same penalty, as in a duel that binds both.")]
        [DefaultValue(false)]
        public bool BindsSpellUser
        {
            get
            {
                return _BindsSpellUser;
            }
            set
            {
                _BindsSpellUser = value;
            }
        }

        [Category("Mark")]
        [Description("The mark of the spell the creature needs to have the penalty, as one it got by failing its save. Empty for none.")]
        [DefaultValue("")]
        public string BearerMark
        {
            get
            {
                return _BearerMark;
            }
            set
            {
                _BearerMark = value;
            }
        }

        [Category("Mark")]
        [Description("The mark of the spell that frees an opponent from the penalty of the creature the spell affects. Empty for none.")]
        [DefaultValue("")]
        public string ExemptMark
        {
            get
            {
                return _ExemptMark;
            }
            set
            {
                _ExemptMark = value;
            }
        }

        #endregion
    }
}
