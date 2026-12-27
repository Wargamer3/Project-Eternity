using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character saves before the other creatures of an area, for one whose reaction to that save can help or spare them. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveSavesFirstInAreasEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Saves First In Areas";

        public PassiveSavesFirstInAreasEffect()
            : base(Name, false)
        {
        }

        public PassiveSavesFirstInAreasEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.SavesFirstInAreas = true;
            return "Saves first";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveSavesFirstInAreasEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
