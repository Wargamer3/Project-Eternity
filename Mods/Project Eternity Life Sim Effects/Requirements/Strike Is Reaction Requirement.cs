using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made as a reaction, as a Reactive Strike.
    public sealed class StrikeIsReactionRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public StrikeIsReactionRequirement()
            : this(null)
        {
        }

        public StrikeIsReactionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Is Reaction", Params)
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
            return Params.BattleContext.Roll.IsReaction != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeIsReactionRequirement NewRequirement = new StrikeIsReactionRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeIsReactionRequirement CopyRequirement = (StrikeIsReactionRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Strike")]
        [Description("Valid when it isn't one instead.")]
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
