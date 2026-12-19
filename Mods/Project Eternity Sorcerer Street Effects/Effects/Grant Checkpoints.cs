using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class GrantCheckpointsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Grant Checkpoints";

        public GrantCheckpointsEffect()
            : base(Name, false)
        {
        }

        public GrantCheckpointsEffect(SorcererStreetBattleParams Params)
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
            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, SpellBoardValue.GetCheckpointValue(Params.Map, SpellContext.Target));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player CreatureOwner = LocalContext.SelfCreature.Owner;

            foreach (SorcererStreetMap.Checkpoints ActiveCheckpoint in Params.Map.ListCheckpoint)
            {
                if (!CreatureOwner.ListPassedCheckpoint.Contains(ActiveCheckpoint))
                {
                    CreatureOwner.ListPassedCheckpoint.Add(ActiveCheckpoint);
                }
            }

            return "Fort clearance";
        }

        protected override BaseEffect DoCopy()
        {
            return new GrantCheckpointsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
