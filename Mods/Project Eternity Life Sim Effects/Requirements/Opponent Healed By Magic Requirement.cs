using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when magic gave Hit Points back to the opponent in the last 24 hours.
    public sealed class OpponentHealedByMagicRequirement : LifeSimRequirement
    {
        private string _Tradition = "";
        private bool _Excluded = false;

        public OpponentHealedByMagicRequirement()
            : this(null)
        {
        }

        public OpponentHealedByMagicRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Healed By Magic", Params)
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

            return MagicalHealingMemory.WasHealed(Params.BattleContext.Opponent, _Tradition) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHealedByMagicRequirement NewRequirement = new OpponentHealedByMagicRequirement(Params);
            NewRequirement._Tradition = _Tradition;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHealedByMagicRequirement CopyRequirement = (OpponentHealedByMagicRequirement)Copy;
            _Tradition = CopyRequirement._Tradition;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The tradition of that magic, as Divine. Empty for any.")]
        [DefaultValue("")]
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
        [Description("Valid when it didn't instead.")]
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
