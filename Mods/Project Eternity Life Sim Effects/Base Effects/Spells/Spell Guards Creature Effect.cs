using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell makes a guardian with Hit Points of its own, which takes a part of the damage of the creature it protects until it has none left. Added at the Spell Cast
    // moment; the Spell Guard Takes Damage effect spends them.
    public sealed class SpellGuardsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Guards Creature";

        private int _HitPoints = 50;
        private int _HitPointsPerHeighten = 10;
        private int _AbsorbedDamage = 10;

        public SpellGuardsCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellGuardsCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPoints = BR.ReadInt32();
            _HitPointsPerHeighten = BR.ReadInt32();
            _AbsorbedDamage = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerHeighten);
            BW.Write(_AbsorbedDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            int RanksAbove = Math.Max(0, LastingSpell.CastRank - LastingSpell.CastSpell.Rank);
            LastingSpell.Guard = new SpellGuard(_HitPoints + _HitPointsPerHeighten * RanksAbove, _AbsorbedDamage);
            return "A guardian with " + LastingSpell.Guard.HitPoints + " Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGuardsCreatureEffect NewEffect = new SpellGuardsCreatureEffect(Params);
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerHeighten = _HitPointsPerHeighten;
            NewEffect._AbsorbedDamage = _AbsorbedDamage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGuardsCreatureEffect CopyEffect = (SpellGuardsCreatureEffect)Copy;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerHeighten = CopyEffect._HitPointsPerHeighten;
            _AbsorbedDamage = CopyEffect._AbsorbedDamage;
        }

        #region Properties

        [Category("Guardian")]
        [Description("Its Hit Points.")]
        [DefaultValue(50)]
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

        [Category("Guardian")]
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

        [Category("Guardian")]
        [Description("How much of the damage of each blow it takes.")]
        [DefaultValue(10)]
        public int AbsorbedDamage
        {
            get
            {
                return _AbsorbedDamage;
            }

            set
            {
                _AbsorbedDamage = value;
            }
        }

        #endregion
    }
}
