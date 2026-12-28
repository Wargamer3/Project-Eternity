using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature resists the damage, and the lasting spell keeps what it prevented, for an attack later. Runs at the Would Take Damage moment of the spell.
    public sealed class DamageStoredBySpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Damage Stored By Spell";

        private string _DamageTypes = "All";
        private int _Resistance = 5;
        private int _ResistancePerHeighten = 0;

        public DamageStoredBySpellEffect()
            : base(Name, false)
        {
        }

        public DamageStoredBySpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Resistance = BR.ReadInt32();
            _ResistancePerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Resistance);
            BW.Write(_ResistancePerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Resistance = _Resistance + _ResistancePerHeighten * SpellCastContext.HeightenSteps;
            DamageProtection StoringProtection = new DamageProtection(Params.BattleContext.ThreatenedCreature, _DamageTypes, Resistance);
            StoringProtection.StoringSpell = SpellCastContext.LastingSpell;
            Params.DamageContext.Reactions.ListProtection.Add(StoringProtection);
            return "Stores up to " + Resistance;
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            DamageStoredBySpellEffect NewEffect = new DamageStoredBySpellEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Resistance = _Resistance;
            NewEffect._ResistancePerHeighten = _ResistancePerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DamageStoredBySpellEffect CopyEffect = (DamageStoredBySpellEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Resistance = CopyEffect._Resistance;
            _ResistancePerHeighten = CopyEffect._ResistancePerHeighten;
        }

        #region Properties

        [Category("Effects")]
        [Description("The damage types, separated by |, such as Fire|Cold, or All.")]
        [DefaultValue("All")]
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

        [Category("Effects")]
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

        [Category("Effects")]
        [Description("Added for each heightening of the spell.")]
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

        #endregion
    }
}
