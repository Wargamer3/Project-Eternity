using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the flat check that ends a persistent damage of the types is easier for the creatures it affects.
    public sealed class SpellPersistentCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Persistent Check";

        private string _DamageTypes = "Acid";
        private int _DifficultyClass = 10;

        public SpellPersistentCheckEffect()
            : base(Name, false)
        {
        }

        public SpellPersistentCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _DifficultyClass = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_DifficultyClass);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListPersistentCheck.Add(new ActiveSpellPersistentCheck(_DamageTypes, _DifficultyClass));
            return "Persistent " + _DamageTypes + " ends on " + _DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            SpellPersistentCheckEffect NewEffect = new SpellPersistentCheckEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._DifficultyClass = _DifficultyClass;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPersistentCheckEffect CopyEffect = (SpellPersistentCheckEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _DifficultyClass = CopyEffect._DifficultyClass;
        }

        #region Properties

        [Category("Persistent Damage")]
        [Description("The types of damage, separated by |, or All.")]
        [DefaultValue("Acid")]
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

        [Category("Persistent Damage")]
        [Description("The DC of the flat check, instead of 15.")]
        [DefaultValue(10)]
        public int DifficultyClass
        {
            get
            {
                return _DifficultyClass;
            }
            set
            {
                _DifficultyClass = value;
            }
        }

        #endregion
    }
}
