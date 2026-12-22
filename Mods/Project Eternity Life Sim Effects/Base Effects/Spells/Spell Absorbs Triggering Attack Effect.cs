using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something takes the hit that triggered the reaction spell in the target's place, as a wooden double: its Hardness and Hit Points hold the damage, and the target
    // takes only what is left, without the hit's other effects. Added at the Spell Cast moment of a spell cast as the reaction to a hit.
    public sealed class SpellAbsorbsTriggeringAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Absorbs Triggering Attack";

        private string _AbsorberName = "wooden double";
        private int _Hardness = 5;
        private int _HitPoints = 20;
        private int _HitPointsPerHeighten = 10;

        public SpellAbsorbsTriggeringAttackEffect()
            : base(Name, false)
        {
        }

        public SpellAbsorbsTriggeringAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AbsorberName = BR.ReadString();
            _Hardness = BR.ReadInt32();
            _HitPoints = BR.ReadInt32();
            _HitPointsPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AbsorberName);
            BW.Write(_Hardness);
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Outcome.TriggeringAttackAbsorber = new AttackAbsorber(_AbsorberName, _Hardness, _HitPoints + _HitPointsPerHeighten * SpellCastContext.HeightenSteps);

            return "Absorbs the attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAbsorbsTriggeringAttackEffect NewEffect = new SpellAbsorbsTriggeringAttackEffect(Params);

            NewEffect._AbsorberName = _AbsorberName;
            NewEffect._Hardness = _Hardness;
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerHeighten = _HitPointsPerHeighten;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAbsorbsTriggeringAttackEffect CopyEffect = (SpellAbsorbsTriggeringAttackEffect)Copy;

            _AbsorberName = CopyEffect._AbsorberName;
            _Hardness = CopyEffect._Hardness;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerHeighten = CopyEffect._HitPointsPerHeighten;
        }

        #region Properties

        [Category("Absorber")]
        [Description("What takes the hit, as the log names it.")]
        [DefaultValue("wooden double")]
        public string AbsorberName
        {
            get
            {
                return _AbsorberName;
            }
            set
            {
                _AbsorberName = value;
            }
        }

        [Category("Absorber")]
        [Description("Its Hardness.")]
        [DefaultValue(5)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }
            set
            {
                _Hardness = value;
            }
        }

        [Category("Absorber")]
        [Description("Its Hit Points.")]
        [DefaultValue(20)]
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

        [Category("Absorber")]
        [Description("The Hit Points added for each heighten interval above the spell's rank.")]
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

        #endregion
    }
}
