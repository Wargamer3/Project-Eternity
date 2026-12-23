using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The line that casts a spell for several creatures at those chosen so far, outside an encounter.
    /// </summary>
    public sealed class ActionPanelSpellTargetsChosenOutsideEncounter : ActionPanelLifeSimPlayer
    {
        private readonly OutsideSpellCast CastWay;
        private readonly List<PlayerCharacter> ListChosenTarget;

        public ActionPanelSpellTargetsChosenOutsideEncounter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OutsideSpellCast CastWay,
            List<PlayerCharacter> ListChosenTarget)
            : base("SpellTargetsChosenOutsideEncounter", Owner, MapManager, Panels, true)
        {
            this.CastWay = CastWay;
            this.ListChosenTarget = ListChosenTarget;
        }

        public override void OnSelect()
        {
            CastWay.Begin(ListChosenTarget);
            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellTargetsChosenOutsideEncounter(Owner, MapManager, ListActionMenuChoice, CastWay, ListChosenTarget);
        }

        public override string ToString()
        {
            List<string> ListTargetName = new List<string>();
            foreach (PlayerCharacter ChosenTarget in ListChosenTarget)
            {
                ListTargetName.Add(ChosenTarget.Name);
            }

            return "Cast on " + string.Join(", ", ListTargetName);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
