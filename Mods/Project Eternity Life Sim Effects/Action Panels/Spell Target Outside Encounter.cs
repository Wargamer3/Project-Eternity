using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature a spell can be cast at outside an encounter. Selecting the line casts the spell, or goes on to the next target of a spell for several creatures.
    /// </summary>
    public sealed class ActionPanelSpellTargetOutsideEncounter : ActionPanelLifeSimPlayer
    {
        private readonly OutsideSpellCast CastWay;
        // The targets chosen so far, the creature of the line last.
        private readonly List<PlayerCharacter> ListChosenTarget;

        public ActionPanelSpellTargetOutsideEncounter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OutsideSpellCast CastWay,
            List<PlayerCharacter> ListChosenTarget)
            : base("SpellTargetOutsideEncounter", Owner, MapManager, Panels, true)
        {
            this.CastWay = CastWay;
            this.ListChosenTarget = ListChosenTarget;
        }

        // The creatures that can join the targets already chosen, one line each, after the line that casts the spell at those.
        public static ActionPanelExplorationChoice CreateTargetMenu(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OutsideSpellCast CastWay,
            List<PlayerCharacter> ListChosenTarget)
        {
            List<ActionPanel> ListTargetPanel = new List<ActionPanel>();
            if (ListChosenTarget.Count > 0)
            {
                ListTargetPanel.Add(new ActionPanelSpellTargetsChosenOutsideEncounter(Owner, MapManager, Panels, CastWay, ListChosenTarget));
            }

            foreach (PlayerCharacter AvailableTarget in CastWay.GetTargets(ListChosenTarget))
            {
                List<PlayerCharacter> ListExtendedTarget = new List<PlayerCharacter>(ListChosenTarget);
                ListExtendedTarget.Add(AvailableTarget);
                ListTargetPanel.Add(new ActionPanelSpellTargetOutsideEncounter(Owner, MapManager, Panels, CastWay, ListExtendedTarget));
            }

            string Prompt = CastWay.SpellToCast.CastSpell.Name + "    Choose a target";
            if (CastWay.GetMaxTargets() > 1)
            {
                Prompt = CastWay.SpellToCast.CastSpell.Name + "    Choose target " + (ListChosenTarget.Count + 1) + " of " + CastWay.GetMaxTargets();
            }

            return new ActionPanelExplorationChoice(Owner, MapManager, Panels, Prompt, ListTargetPanel);
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (ListChosenTarget.Count < CastWay.GetMaxTargets() && CastWay.GetTargets(ListChosenTarget).Count > 0)
            {
                AddToPanelListAndSelect(CreateTargetMenu(Owner, MapManager, ListActionMenuChoice, CastWay, ListChosenTarget));
                return;
            }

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
            return new ActionPanelSpellTargetOutsideEncounter(Owner, MapManager, ListActionMenuChoice, CastWay, ListChosenTarget);
        }

        public override string ToString()
        {
            PlayerCharacter LineTarget = ListChosenTarget[ListChosenTarget.Count - 1];
            return LineTarget.Name + "  " + LineTarget.CurrentHP + "/" + LineTarget.MaxHP + " HP";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
