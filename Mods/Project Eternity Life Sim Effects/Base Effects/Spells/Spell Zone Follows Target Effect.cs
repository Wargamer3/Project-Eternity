using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell, an emanation, surrounds the target of the cast instead of the spell user, and moves with it. Added after the Spell Zone effect.
    public sealed class SpellZoneFollowsTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Follows Target";

        private bool _IncludesTarget = true;

        public SpellZoneFollowsTargetEffect()
            : base(Name, false)
        {
        }

        public SpellZoneFollowsTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IncludesTarget = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IncludesTarget);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            // The cast is checked before its target is chosen.
            if (SpellCastContext.Target != null && LastingSpell.ListZone.Count > 0)
            {
                SpellZone FollowingZone = LastingSpell.ListZone[LastingSpell.ListZone.Count - 1];
                FollowingZone.CenterCreature = SpellCastContext.Target;
                FollowingZone.IncludesCenter = _IncludesTarget;
            }

            return "Zone around the target";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneFollowsTargetEffect NewEffect = new SpellZoneFollowsTargetEffect(Params);

            NewEffect._IncludesTarget = _IncludesTarget;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneFollowsTargetEffect CopyEffect = (SpellZoneFollowsTargetEffect)Copy;

            _IncludesTarget = CopyEffect._IncludesTarget;
        }

        #region Properties

        [Category("Zone")]
        [Description("The zone holds the target too, not only the creatures around it.")]
        [DefaultValue(true)]
        public bool IncludesTarget
        {
            get
            {
                return _IncludesTarget;
            }
            set
            {
                _IncludesTarget = value;
            }
        }

        #endregion
    }
}
