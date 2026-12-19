using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class InvadeFromHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Invade From Hand";

        public InvadeFromHandEffect()
            : base(Name, false)
        {
        }

        public InvadeFromHandEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext.HandSpell == null || SpellContext.HandSpell.DiscardCost != 0)
            {
                return false;
            }
            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;
            long BoardGoldValue = SpellInvasion.GetInvasionFromHandValue(Params.Map, SpellContext, ResourceEstimates.SpellCost);
            ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            Player SpellUser = TargetSpellContext.SpellUser;
            TerrainSorcererStreet EnemyTerritory = TargetSpellContext.Terrain;
            int InvadingCreatureIndex = SpellUser.ListCardInHand.IndexOf(TargetSpellContext.SelectedCard);
            CreatureCard InvadingCreature = SpellUser.GetCreatureInHand(InvadingCreatureIndex);
            SorcererStreetMap Map = Params.Map;
            SpellInvasion Invasion = new SpellInvasion(SpellUser, InvadingCreature, null, EnemyTerritory);
            SpellUser.ListCardInHand.RemoveAt(InvadingCreatureIndex);
            TargetSpellContext.FollowUp.AddPanel(new ActionPanelSpellInvasion(Map, Invasion));
            return "Invade from hand";
        }

        protected override BaseEffect DoCopy()
        {
            return new InvadeFromHandEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
