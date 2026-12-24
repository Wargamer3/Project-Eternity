using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike is one the spell has its user make, as part of its cast or of its Sustain (Spell Strike).
    public sealed class StrikeMadeBySpellRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public StrikeMadeBySpellRequirement()
            : this(null)
        {
        }

        public StrikeMadeBySpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Made By Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return (Params.BattleContext.Roll.MakingSpell == Params.SpellCastContext.LastingSpell) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeMadeBySpellRequirement NewRequirement = new StrikeMadeBySpellRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeMadeBySpellRequirement CopyRequirement = (StrikeMadeBySpellRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Strike")]
        [Description("True for the other Strikes instead.")]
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
