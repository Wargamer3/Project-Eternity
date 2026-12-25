using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike of the action that shapes the spell delivers it: the degree of the Strike is that of its spell attack, and a save against it is rolled unless the Strike
    // critically failed. It reaches the creature struck alone, whatever its area or its targets, unless it keeps its area. Runs at the Shapes Spell moment, with a Life Sim
    // Spell Strike.
    public sealed class SpellDeliveredByStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Delivered By Strike";

        private bool _NeedsHit = false;

        public SpellDeliveredByStrikeEffect()
            : base(Name, false)
        {
        }

        public SpellDeliveredByStrikeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NeedsHit = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_NeedsHit);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellStrikeDelivery Delivery = SpellCastContext.StrikeDelivery;
            bool HadArea = CastableSpell.HasArea(SpellCastContext.Area);
            Delivery.IsRequested = true;
            Delivery.NeedsHit = _NeedsHit;
            Delivery.ReachesEveryHit = HadArea || SpellCastContext.MaxTargets > 1 || SpellCastContext.Spread.SecondTargetFeet > 0;
            SpellCastContext.MaxTargets = 1;
            SpellCastContext.TargetsCreatures = true;
            SpellCastContext.Spread.Clear();
            if (HadArea && !Delivery.KeepsArea)
            {
                SpellCastContext.Area = Spell.Areas.None;
                SpellCastContext.AreaAroundTarget = false;
                SpellCastContext.AreaFromTarget = false;
                SpellCastContext.AreaCount = 1;
                SpellCastContext.UnderwaterAreaCount = 0;
                SpellCastContext.AnchorLineCount = 0;
            }

            return "Delivered by a Strike";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDeliveredByStrikeEffect NewEffect = new SpellDeliveredByStrikeEffect(Params);
            NewEffect._NeedsHit = _NeedsHit;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDeliveredByStrikeEffect CopyEffect = (SpellDeliveredByStrikeEffect)Copy;
            _NeedsHit = CopyEffect._NeedsHit;
        }

        #region Properties

        [Category("Delivery")]
        [Description("The spell reaches the creatures the Strikes hit alone: all of them for one with an area or several targets, or else the first one. For an action that makes several Strikes.")]
        [DefaultValue(false)]
        public bool NeedsHit
        {
            get
            {
                return _NeedsHit;
            }

            set
            {
                _NeedsHit = value;
            }
        }

        #endregion
    }
}
