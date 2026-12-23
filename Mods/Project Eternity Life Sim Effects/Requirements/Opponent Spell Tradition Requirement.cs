using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent can cast spells of a tradition, as divine ones.
    public sealed class OpponentSpellTraditionRequirement : LifeSimRequirement
    {
        private string _Tradition = "Divine";
        private bool _Excluded = false;

        public OpponentSpellTraditionRequirement()
            : this(null)
        {
        }

        public OpponentSpellTraditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Spell Tradition", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Tradition = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Tradition);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.Combat.HasSpellcastingTradition(_Tradition) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSpellTraditionRequirement NewRequirement = new OpponentSpellTraditionRequirement(Params);
            NewRequirement._Tradition = _Tradition;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSpellTraditionRequirement CopyRequirement = (OpponentSpellTraditionRequirement)Copy;
            _Tradition = CopyRequirement._Tradition;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Arcane, Divine, Occult or Primal.")]
        [DefaultValue("Divine")]
        public string Tradition
        {
            get
            {
                return _Tradition;
            }
            set
            {
                _Tradition = value;
            }
        }

        [Category("Opponent")]
        [Description("True for an opponent that casts none.")]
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
