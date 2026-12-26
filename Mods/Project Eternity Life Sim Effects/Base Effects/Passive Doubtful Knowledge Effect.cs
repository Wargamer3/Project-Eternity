using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the character fails to Recall Knowledge, but not critically, it learns the true answer and a false one without knowing which is which.
    public sealed class PassiveDoubtfulKnowledgeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Doubtful Knowledge";

        public PassiveDoubtfulKnowledgeEffect()
            : base(Name, false)
        {
        }

        public PassiveDoubtfulKnowledgeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.KnowledgeTraining.RecallsDoubtfully = true;
            return "Doubtful knowledge";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveDoubtfulKnowledgeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
