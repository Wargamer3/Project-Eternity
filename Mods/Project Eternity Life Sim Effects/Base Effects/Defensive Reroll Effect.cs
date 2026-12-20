using System;
using ProjectEternity.Core;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Rerolls the roll made against the character and keeps the natural roll that is better for it: the lower one of an attack, the higher one of a save.
    public sealed class DefensiveRerollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Defensive Reroll";

        public DefensiveRerollEffect()
            : base(Name, false)
        {
        }

        public DefensiveRerollEffect(LifeSimCharacterParams Params)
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

        // The AI always uses it.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimDefensiveRollContext RollContext = Params.DefensiveRollContext;
            int NewNatural = RandomHelper.Next(20) + 1;
            if (RollContext.RollKind == DefensiveRollKinds.Attack)
            {
                RollContext.SelectedNatural = Math.Min(RollContext.SelectedNatural, NewNatural);
            }
            else
            {
                RollContext.SelectedNatural = Math.Max(RollContext.SelectedNatural, NewNatural);
            }

            return "Rerolled " + NewNatural;
        }

        protected override BaseEffect DoCopy()
        {
            DefensiveRerollEffect NewEffect = new DefensiveRerollEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
