using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of its save, the creature the spell targets takes a share of the hurt that would bring the spell user to 0 Hit Points, which triggered the
    // spell, and the spell user takes the rest, keeping at least the Hit Points (SpellHurtShare). Added at the Spell Cast moment.
    public sealed class SpellTargetTakesTriggeringHurtEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Target Takes Triggering Hurt";

        private string _When = "Success";
        private SpellHurtShare.Shares _Share = SpellHurtShare.Shares.Half;
        private bool _KillsAtZeroHitPoints = false;
        private int _SpellUserMinimumHitPoints = 1;

        public SpellTargetTakesTriggeringHurtEffect()
            : base(Name, false)
        {
        }

        public SpellTargetTakesTriggeringHurtEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _Share = (SpellHurtShare.Shares)BR.ReadByte();
            _KillsAtZeroHitPoints = BR.ReadBoolean();
            _SpellUserMinimumHitPoints = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write((byte)_Share);
            BW.Write(_KillsAtZeroHitPoints);
            BW.Write(_SpellUserMinimumHitPoints);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Hurt != null && !Trigger.Hurt.IsTaken;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            // A cast prepared before its trigger is known, as for its choices, has no hurt to share yet.
            if (SpellCastContext.Trigger == null)
            {
                return Name;
            }

            SpellCastContext.Outcome.ListHurtShare.Add(new SpellHurtShare(_When, _Share, _KillsAtZeroHitPoints, _SpellUserMinimumHitPoints, SpellCastContext.Trigger.Hurt));

            return "Spell target takes triggering hurt";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTargetTakesTriggeringHurtEffect NewEffect = new SpellTargetTakesTriggeringHurtEffect(Params);

            NewEffect._When = _When;
            NewEffect._Share = _Share;
            NewEffect._KillsAtZeroHitPoints = _KillsAtZeroHitPoints;
            NewEffect._SpellUserMinimumHitPoints = _SpellUserMinimumHitPoints;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTargetTakesTriggeringHurtEffect CopyEffect = (SpellTargetTakesTriggeringHurtEffect)Copy;

            _When = CopyEffect._When;
            _Share = CopyEffect._Share;
            _KillsAtZeroHitPoints = CopyEffect._KillsAtZeroHitPoints;
            _SpellUserMinimumHitPoints = CopyEffect._SpellUserMinimumHitPoints;
        }

        #region Properties

        [Category("Hurt")]
        [Description("The degrees of the target's save, separated by |, as Failure|CriticalFailure.")]
        [DefaultValue("Success")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Hurt")]
        [Description("How much of the hurt the target takes: half of it or all of it.")]
        [DefaultValue(SpellHurtShare.Shares.Half)]
        public SpellHurtShare.Shares Share
        {
            get
            {
                return _Share;
            }
            set
            {
                _Share = value;
            }
        }

        [Category("Hurt")]
        [Description("True when the target dies if its share brings it to 0 Hit Points, as a death effect.")]
        [DefaultValue(false)]
        public bool KillsAtZeroHitPoints
        {
            get
            {
                return _KillsAtZeroHitPoints;
            }
            set
            {
                _KillsAtZeroHitPoints = value;
            }
        }

        [Category("Hurt")]
        [Description("The Hit Points the spell user keeps at least when the target takes its share.")]
        [DefaultValue(1)]
        public int SpellUserMinimumHitPoints
        {
            get
            {
                return _SpellUserMinimumHitPoints;
            }
            set
            {
                _SpellUserMinimumHitPoints = value;
            }
        }

        #endregion
    }
}
