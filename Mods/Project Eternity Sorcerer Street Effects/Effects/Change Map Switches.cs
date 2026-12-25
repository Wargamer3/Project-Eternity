using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Turns the paths of the board as the map change switches do, the spell user draws a card when the board has none.
    /// </summary>
    public sealed class ChangeMapSwitchesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Change Map Switches";

        public ChangeMapSwitchesEffect()
            : this(null)
        {
        }

        public ChangeMapSwitchesEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            if (!HasMapSwitch())
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetExpectedDrawValue(SpellContext.SpellUser.ListRemainingCardInDeck));
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            if (!HasMapSwitch())
            {
                SpellContext.SpellUser.DrawCards(Params, 1);
                return "Drew 1 Card";
            }

            if (Params.Map.HasPathSwitch)
            {
                Params.Map.PathSwitches.SetOpenExit(!Params.Map.PathSwitches.OpensSecondExit);
                SorcererStreetAudio.PlayRouteChanged(Params.Map);
                return "Every path switch changed";
            }

            SpellContext.FollowUp.AddPanel(new ActionPanelMapChangeSwitch(Params.Map, Params.Map.ListPlayer.IndexOf(SpellContext.SpellUser)));
            return "Route Change";
        }

        private bool HasMapSwitch()
        {
            if (Params.Map.HasPathSwitch)
            {
                return true;
            }

            foreach (TerrainSorcererStreet BoardSquare in Params.Map.GetBoardSquares())
            {
                if (BoardSquare is MapChangeSwitchTerrain)
                {
                    return true;
                }
            }

            return false;
        }

        protected override BaseEffect DoCopy()
        {
            return new ChangeMapSwitchesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
