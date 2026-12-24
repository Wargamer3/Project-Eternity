using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An ally that failed to find the opponent as it Seeks finds it all the same. Runs at the Ally Seeks moment.
    public sealed class GuidesSeekEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Guides Seek";

        public GuidesSeekEffect()
            : base(Name, false)
        {
        }

        public GuidesSeekEffect(LifeSimCharacterParams Params)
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
            Params.SeekContext.IsGuided = true;
            return "Shows where it is";
        }

        protected override BaseEffect DoCopy()
        {
            GuidesSeekEffect NewEffect = new GuidesSeekEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
