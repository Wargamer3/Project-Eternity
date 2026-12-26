using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One skill of the character always tells it about the creatures with a trait, as a fitting Lore does.
    public sealed class PassiveTraitKnowledgeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Trait Knowledge";

        private string _SkillPath = "Warfare Lore";
        private string _TraitNames = "Troop";
        private int _RarityReduction = 0;

        public PassiveTraitKnowledgeEffect()
            : base(Name, false)
        {
        }

        public PassiveTraitKnowledgeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _TraitNames = BR.ReadString();
            _RarityReduction = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_TraitNames);
            BW.Write(_RarityReduction);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (string TraitName in _TraitNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.BattleContext.Self.Combat.KnowledgeTraining.AddTraitKnowledge(new TraitKnowledge(_SkillPath, TraitName, _RarityReduction));
            }

            return _SkillPath + " tells about " + _TraitNames;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTraitKnowledgeEffect NewEffect = new PassiveTraitKnowledgeEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._TraitNames = _TraitNames;
            NewEffect._RarityReduction = _RarityReduction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTraitKnowledgeEffect CopyEffect = (PassiveTraitKnowledgeEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _TraitNames = CopyEffect._TraitNames;
            _RarityReduction = CopyEffect._RarityReduction;
        }

        #region Properties

        [Category("Knowledge")]
        [Description("The skill, as Warfare Lore.")]
        [DefaultValue("Warfare Lore")]
        public string SkillPath
        {
            get
            {
                return _SkillPath;
            }

            set
            {
                _SkillPath = value;
            }
        }

        [Category("Knowledge")]
        [Description("The traits of the creatures, separated by |, as Troop.")]
        [DefaultValue("Troop")]
        public string TraitNames
        {
            get
            {
                return _TraitNames;
            }

            set
            {
                _TraitNames = value;
            }
        }

        [Category("Knowledge")]
        [Description("How much less the rarity of the creature adds to the DC.")]
        [DefaultValue(0)]
        public int RarityReduction
        {
            get
            {
                return _RarityReduction;
            }

            set
            {
                _RarityReduction = value;
            }
        }

        #endregion
    }
}
