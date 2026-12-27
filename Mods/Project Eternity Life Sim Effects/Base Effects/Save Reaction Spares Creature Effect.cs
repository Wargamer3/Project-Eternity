using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the creature saves against doesn't affect it, whatever the result, as one that turned to stone. Runs at the Before Save and Save Result moments.
    public sealed class SaveReactionSparesCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Spares Creature";

        public SaveReactionSparesCreatureEffect()
            : base(Name, false)
        {
        }

        public SaveReactionSparesCreatureEffect(LifeSimCharacterParams Params)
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
            Params.SaveContext.Save.IsSpared = true;
            return "Spared";
        }

        protected override BaseEffect DoCopy()
        {
            return new SaveReactionSparesCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
