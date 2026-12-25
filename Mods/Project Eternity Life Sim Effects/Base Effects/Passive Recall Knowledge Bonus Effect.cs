using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character recalls what it knows of creatures better than its skills alone would allow. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveRecallKnowledgeBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Recall Knowledge Bonus";

        private int _Bonus = 1;

        public PassiveRecallKnowledgeBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveRecallKnowledgeBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.RecallKnowledgeBonus += _Bonus;
            return "Recall Knowledge +" + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveRecallKnowledgeBonusEffect NewEffect = new PassiveRecallKnowledgeBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveRecallKnowledgeBonusEffect CopyEffect = (PassiveRecallKnowledgeBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Knowledge")]
        [Description("Added to its checks to Recall Knowledge.")]
        [DefaultValue(1)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
