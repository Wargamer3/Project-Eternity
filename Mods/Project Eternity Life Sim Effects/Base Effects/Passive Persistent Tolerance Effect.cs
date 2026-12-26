using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The persistent damage of some types ends more easily for the character.
    public sealed class PassivePersistentToleranceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Persistent Tolerance";

        private string _DamageTypes = "Bleed";
        private int _DifficultyClass = 10;
        private int _HelpedDifficultyClass = 5;

        public PassivePersistentToleranceEffect()
            : base(Name, false)
        {
        }

        public PassivePersistentToleranceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _DifficultyClass = BR.ReadInt32();
            _HelpedDifficultyClass = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_DifficultyClass);
            BW.Write(_HelpedDifficultyClass);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListPersistentTolerance.Add(new PersistentTolerance(_DamageTypes, _DifficultyClass, _HelpedDifficultyClass));
            return "Persistent " + _DamageTypes + " damage ends at DC " + _DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            PassivePersistentToleranceEffect NewEffect = new PassivePersistentToleranceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._DifficultyClass = _DifficultyClass;
            NewEffect._HelpedDifficultyClass = _HelpedDifficultyClass;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassivePersistentToleranceEffect CopyEffect = (PassivePersistentToleranceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _DifficultyClass = CopyEffect._DifficultyClass;
            _HelpedDifficultyClass = CopyEffect._HelpedDifficultyClass;
        }

        #region Properties

        [Category("Persistent Damage")]
        [Description("The types of damage, separated by |, or All.")]
        [DefaultValue("Bleed")]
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
        [Description("The DC of the flat check that ends it, instead of 15.")]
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

        [Category("Persistent Damage")]
        [Description("The DC of that check with effective help, instead of 10.")]
        [DefaultValue(5)]
        public int HelpedDifficultyClass
        {
            get
            {
                return _HelpedDifficultyClass;
            }

            set
            {
                _HelpedDifficultyClass = value;
            }
        }

        #endregion
    }
}
