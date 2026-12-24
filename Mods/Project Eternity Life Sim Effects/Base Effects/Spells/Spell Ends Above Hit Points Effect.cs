using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends for a creature it affects once that one has more than a part of its Hit Points, as the wrath of one badly hurt. Added at the Spell Cast moment.
    public sealed class SpellEndsAboveHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends Above Hit Points";

        private int _Percent = 50;

        public SpellEndsAboveHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellEndsAboveHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Percent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.MaximumHitPointsPercent = _Percent;
            return "Ends above " + _Percent + "% of the Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsAboveHitPointsEffect NewEffect = new SpellEndsAboveHitPointsEffect(Params);
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEndsAboveHitPointsEffect CopyEffect = (SpellEndsAboveHitPointsEffect)Copy;
            _Percent = CopyEffect._Percent;
        }

        #region Properties

        [Category("Duration")]
        [Description("The percentage of its maximum Hit Points above which it ends.")]
        [DefaultValue(50)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
