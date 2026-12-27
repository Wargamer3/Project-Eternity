using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What is about to change the roll at the Fate Twisted moment is a misfortune, or a fortune.
    public sealed class TwistedFateKindRequirement : LifeSimRequirement
    {
        private bool _IsMisfortune = true;

        public TwistedFateKindRequirement()
            : this(null)
        {
        }

        public TwistedFateKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Twisted Fate Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IsMisfortune = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_IsMisfortune);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.Trigger.Twist.IsMisfortune == _IsMisfortune;
        }

        public override BaseSkillRequirement Copy()
        {
            TwistedFateKindRequirement NewRequirement = new TwistedFateKindRequirement(Params);
            NewRequirement._IsMisfortune = _IsMisfortune;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TwistedFateKindRequirement CopyRequirement = (TwistedFateKindRequirement)Copy;
            _IsMisfortune = CopyRequirement._IsMisfortune;
        }

        #region Properties

        [Category("Reaction")]
        [Description("True for a misfortune, false for a fortune.")]
        [DefaultValue(true)]
        public bool IsMisfortune
        {
            get
            {
                return _IsMisfortune;
            }

            set
            {
                _IsMisfortune = value;
            }
        }

        #endregion
    }
}
