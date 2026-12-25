using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the last condition of the spell holds, or one beside it, ends it with an Interact action and a skill check, as an arrow it pulls free. Runs at the Spell
    // Cast moment, after the condition is added.
    public sealed class SpellConditionCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition Check";

        private string _SkillName = "Athletics";
        private int _DifficultyClass = 10;

        public SpellConditionCheckEffect()
            : base(Name, false)
        {
        }

        public SpellConditionCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
            _DifficultyClass = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillName);
            BW.Write(_DifficultyClass);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<RollCondition> ListCondition = Params.SpellCastContext.ListCondition;
            if (ListCondition.Count > 0)
            {
                RollCondition LastCondition = ListCondition[ListCondition.Count - 1];
                LastCondition.InteractionsToEnd = 1;
                LastCondition.InteractionCheck = _SkillName;
                LastCondition.SourceDifficulty = _DifficultyClass;
            }

            return _SkillName + " DC " + _DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionCheckEffect NewEffect = new SpellConditionCheckEffect(Params);
            NewEffect._SkillName = _SkillName;
            NewEffect._DifficultyClass = _DifficultyClass;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionCheckEffect CopyEffect = (SpellConditionCheckEffect)Copy;
            _SkillName = CopyEffect._SkillName;
            _DifficultyClass = CopyEffect._DifficultyClass;
        }

        #region Properties

        [Category("Condition")]
        [Description("The skill of the check.")]
        [DefaultValue("Athletics")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }
            set
            {
                _SkillName = value;
            }
        }

        [Category("Condition")]
        [Description("The DC of the check.")]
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
