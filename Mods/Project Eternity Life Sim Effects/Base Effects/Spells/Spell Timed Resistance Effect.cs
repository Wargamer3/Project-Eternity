using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches gets a resistance for a turn: until the end of the turn in progress, as fire eaten, or until the start of its own next turn,
    // as a thick hide. A Strike of the excepted material ignores it. Added at the Spell Cast moment.
    public sealed class SpellTimedResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Timed Resistance";

        private string _DamageTypes = "Physical";
        private int _Resistance = 5;
        private int _ResistancePerHeighten = 0;
        private string _ExceptMaterial = "";
        private bool _EndsAtOwnTurnStart = false;

        public SpellTimedResistanceEffect()
            : base(Name, false)
        {
        }

        public SpellTimedResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Resistance = BR.ReadInt32();
            _ResistancePerHeighten = BR.ReadInt32();
            _ExceptMaterial = BR.ReadString();
            _EndsAtOwnTurnStart = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Resistance);
            BW.Write(_ResistancePerHeighten);
            BW.Write(_ExceptMaterial);
            BW.Write(_EndsAtOwnTurnStart);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Amount = _Resistance + _ResistancePerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.Outcome.ListTimedResistance.Add(new SpellTimedResistance(_DamageTypes, Amount, _ExceptMaterial, _EndsAtOwnTurnStart));

            return "Timed resistance";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTimedResistanceEffect NewEffect = new SpellTimedResistanceEffect(Params);

            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Resistance = _Resistance;
            NewEffect._ResistancePerHeighten = _ResistancePerHeighten;
            NewEffect._ExceptMaterial = _ExceptMaterial;
            NewEffect._EndsAtOwnTurnStart = _EndsAtOwnTurnStart;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTimedResistanceEffect CopyEffect = (SpellTimedResistanceEffect)Copy;

            _DamageTypes = CopyEffect._DamageTypes;
            _Resistance = CopyEffect._Resistance;
            _ResistancePerHeighten = CopyEffect._ResistancePerHeighten;
            _ExceptMaterial = CopyEffect._ExceptMaterial;
            _EndsAtOwnTurnStart = CopyEffect._EndsAtOwnTurnStart;
        }

        #region Properties

        [Category("Resistance")]
        [Description("The damage types, separated by |, such as Fire, Physical or All.")]
        [DefaultValue("Physical")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Resistance")]
        [Description("The resistance.")]
        [DefaultValue(5)]
        public int Resistance
        {
            get
            {
                return _Resistance;
            }
            set
            {
                _Resistance = value;
            }
        }

        [Category("Resistance")]
        [Description("The resistance added for each heighten interval above the spell's rank.")]
        [DefaultValue(0)]
        public int ResistancePerHeighten
        {
            get
            {
                return _ResistancePerHeighten;
            }
            set
            {
                _ResistancePerHeighten = value;
            }
        }

        [Category("Resistance")]
        [Description("The material a Strike ignores the resistance with, such as Adamantine. Empty for none.")]
        [DefaultValue("")]
        public string ExceptMaterial
        {
            get
            {
                return _ExceptMaterial;
            }
            set
            {
                _ExceptMaterial = value;
            }
        }

        [Category("Resistance")]
        [Description("True when the resistance lasts until the start of the creature's own next turn, false for the end of the turn in progress.")]
        [DefaultValue(false)]
        public bool EndsAtOwnTurnStart
        {
            get
            {
                return _EndsAtOwnTurnStart;
            }
            set
            {
                _EndsAtOwnTurnStart = value;
            }
        }

        #endregion
    }
}
