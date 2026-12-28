using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell reaches save against one condition that affects them, the first of those named or of those an effect with the trait gave them. On a success
    // they put it aside for a time. Runs at the Spell Cast moment.
    public sealed class SpellSuspendsConditionOnSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Suspends Condition On Save";

        private string _ConditionNames = "Frightened|Stupefied";
        private string _TraitPath = "";
        private string _SaveName = "Will";
        private int _CircumstanceBonus = 2;
        private int _TurnEnds = 10;

        public SpellSuspendsConditionOnSaveEffect()
            : base(Name, false)
        {
        }

        public SpellSuspendsConditionOnSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionNames = BR.ReadString();
            _TraitPath = BR.ReadString();
            _SaveName = BR.ReadString();
            _CircumstanceBonus = BR.ReadInt32();
            _TurnEnds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionNames);
            BW.Write(_TraitPath);
            BW.Write(_SaveName);
            BW.Write(_CircumstanceBonus);
            BW.Write(_TurnEnds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellConditionSaveFollowUp(_ConditionNames, _TraitPath, _SaveName, _CircumstanceBonus, _TurnEnds));
            return "A save to put a condition aside";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSuspendsConditionOnSaveEffect NewEffect = new SpellSuspendsConditionOnSaveEffect(Params);
            NewEffect._ConditionNames = _ConditionNames;
            NewEffect._TraitPath = _TraitPath;
            NewEffect._SaveName = _SaveName;
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            NewEffect._TurnEnds = _TurnEnds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSuspendsConditionOnSaveEffect CopyEffect = (SpellSuspendsConditionOnSaveEffect)Copy;
            _ConditionNames = CopyEffect._ConditionNames;
            _TraitPath = CopyEffect._TraitPath;
            _SaveName = CopyEffect._SaveName;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
            _TurnEnds = CopyEffect._TurnEnds;
        }

        #region Properties

        [Category("Effects")]
        [Description("The conditions, separated by |, whatever gave them.")]
        [DefaultValue("Frightened|Stupefied")]
        public string ConditionNames
        {
            get
            {
                return _ConditionNames;
            }

            set
            {
                _ConditionNames = value;
            }
        }

        [Category("Effects")]
        [Description("Path of a trait. Any condition an effect with that trait gave counts too. Empty for only those named.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }

            set
            {
                _TraitPath = value;
            }
        }

        [Category("Effects")]
        [Description("The saving throw.")]
        [DefaultValue("Will")]
        public string SaveName
        {
            get
            {
                return _SaveName;
            }

            set
            {
                _SaveName = value;
            }
        }

        [Category("Effects")]
        [Description("The circumstance bonus to it.")]
        [DefaultValue(2)]
        public int CircumstanceBonus
        {
            get
            {
                return _CircumstanceBonus;
            }

            set
            {
                _CircumstanceBonus = value;
            }
        }

        [Category("Effects")]
        [Description("How many of the creature's turns end before the condition comes back.")]
        [DefaultValue(10)]
        public int TurnEnds
        {
            get
            {
                return _TurnEnds;
            }

            set
            {
                _TurnEnds = value;
            }
        }

        #endregion
    }
}
