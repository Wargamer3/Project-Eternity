using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A double of the target appears beside its user and fights for it: it has the attacks, the defenses and the skills of the creature, but none of its abilities, and few
    // Hit Points. Runs at the Spell Cast moment.
    public sealed class SpellDuplicatesTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Duplicates Target";

        private int _HitPoints = 70;
        private int _HitPointsPerHeighten = 10;
        private bool _DealsHalfDamage = false;

        public SpellDuplicatesTargetEffect()
            : base(Name, false)
        {
        }

        public SpellDuplicatesTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPoints = BR.ReadInt32();
            _HitPointsPerHeighten = BR.ReadInt32();
            _DealsHalfDamage = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerHeighten);
            BW.Write(_DealsHalfDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int RanksAbove = Math.Max(0, SpellCastContext.CastRank - SpellCastContext.CastSpell.Rank);
            SpellCastContext.Summon.DuplicateHitPoints = _HitPoints + _HitPointsPerHeighten * RanksAbove;
            SpellCastContext.Summon.DuplicateDealsHalfDamage = _DealsHalfDamage;
            SpellCastContext.LastingSpell.SummonsCreature = true;
            return "Makes a double of its target";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDuplicatesTargetEffect NewEffect = new SpellDuplicatesTargetEffect(Params);
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerHeighten = _HitPointsPerHeighten;
            NewEffect._DealsHalfDamage = _DealsHalfDamage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDuplicatesTargetEffect CopyEffect = (SpellDuplicatesTargetEffect)Copy;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerHeighten = CopyEffect._HitPointsPerHeighten;
            _DealsHalfDamage = CopyEffect._DealsHalfDamage;
        }

        #region Properties

        [Category("Double")]
        [Description("Its Hit Points.")]
        [DefaultValue(70)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        [Category("Double")]
        [Description("How many more for each rank above that of the spell.")]
        [DefaultValue(10)]
        public int HitPointsPerHeighten
        {
            get
            {
                return _HitPointsPerHeighten;
            }

            set
            {
                _HitPointsPerHeighten = value;
            }
        }

        [Category("Double")]
        [Description("True for a flawed double, which deals half damage.")]
        [DefaultValue(false)]
        public bool DealsHalfDamage
        {
            get
            {
                return _DealsHalfDamage;
            }

            set
            {
                _DealsHalfDamage = value;
            }
        }

        #endregion
    }
}
