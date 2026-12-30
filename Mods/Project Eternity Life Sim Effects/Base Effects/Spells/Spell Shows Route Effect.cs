using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell chooses a town as it casts it, and sees the way there drawn on the roads.
    public sealed class SpellShowsRouteEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shows Route";

        public SpellShowsRouteEffect()
            : base(Name, false)
        {
        }

        public SpellShowsRouteEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.NeedsCastChoice = true;
            Params.SpellCastContext.ListCastChoice.AddRange(SpellTownChoices.GetNames());
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellRoute());
            return "Shows a route";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellShowsRouteEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
