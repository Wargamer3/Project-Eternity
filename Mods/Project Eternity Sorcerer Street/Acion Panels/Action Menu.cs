using System;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSorcererStreet : BattleMapActionPanel
    {

        protected SorcererStreetMap Map;
        protected PlayerInput _ActiveInputManager;
        protected override PlayerInput ActiveInputManager => _ActiveInputManager;

        public ActionPanelSorcererStreet(string Name, SorcererStreetMap Map, bool CanCancel = true)
            : base(Name, Map.ListActionMenuChoice, CanCancel)
        {
            this.Map = Map;

            if (Map.ListPlayer.Count > 0)
            {
                _ActiveInputManager = Map.ListPlayer[Map.ActivePlayerIndex].InputManager;
            }
        }

        protected override void OnCancelPanel()
        {
            SorcererStreetAudio.PlayMenuCancel(Map);
        }
    }
}
