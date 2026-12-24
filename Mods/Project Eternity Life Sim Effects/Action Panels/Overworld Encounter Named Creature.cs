using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Names the creatures a spell being cast is about besides its target, as the ally the target must leave alone. A spell that names one is cast as it is chosen; for one that
    /// names several, each line adds or removes a creature and the last line casts the spell.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterNamedCreature : OverworldEncounterPanel
    {
        private readonly SpellNamingChoice Choice;
        private readonly List<PlayerCharacter> ListChosenCreature;
        private List<PlayerCharacter> ListCreature;
        private int MaxCreatures;
        private bool CanNameNoCreature;

        public ActionPanelOverworldEncounterNamedCreature(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, SpellNamingChoice Choice)
            : base("OverworldEncounterNamedCreature", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Choice = Choice;
            ListChosenCreature = new List<PlayerCharacter>();
            ListCreature = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            SpellNamingRules Rules = Choice.GetRules();
            MaxCreatures = Rules.MaxCreatures;
            CanNameNoCreature = Rules.CanNameNoCreature;
            ListCreature = Rules.GetCreatureChoices(Encounter.Fight, Character, Choice.Target);
            ListChosenCreature.Clear();
            ActionMenuCursor = 0;
        }

        // The last line casts the spell once its creatures are chosen, for a spell that names several or can name none.
        private bool HasCastLine()
        {
            return MaxCreatures > 1 || CanNameNoCreature;
        }

        private int GetLineCount()
        {
            if (HasCastLine())
            {
                return ListCreature.Count + 1;
            }

            return ListCreature.Count;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor < GetLineCount() - 1)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (GetLineCount() > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                MapManager.sndConfirm.Play();
                ConfirmLine();
            }

            Owner.EndKeys();
        }

        private void ConfirmLine()
        {
            if (ActionMenuCursor == ListCreature.Count)
            {
                if (ListChosenCreature.Count > 0 || CanNameNoCreature)
                {
                    Cast();
                }

                return;
            }

            PlayerCharacter PointedCreature = ListCreature[ActionMenuCursor];
            if (ListChosenCreature.Contains(PointedCreature))
            {
                ListChosenCreature.Remove(PointedCreature);
            }
            else if (ListChosenCreature.Count < MaxCreatures)
            {
                ListChosenCreature.Add(PointedCreature);
            }

            if (!HasCastLine())
            {
                Cast();
            }
        }

        private void Cast()
        {
            RemoveFromPanelList(this);
            Choice.Cast(Encounter, Character, ListChosenCreature);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Which creature?";
            if (MaxCreatures > 1)
            {
                Prompt = "Which creatures? Up to " + MaxCreatures;
            }
            else if (GetLineCount() == 0)
            {
                Prompt = "No creature it can name";
            }

            TextHelper.DrawText(g, Choice.GetTitle(Encounter) + Prompt, new Vector2(40, 48), Color.LightGray);
            for (int L = 0; L < GetLineCount(); L++)
            {
                Color TextColor = Color.LightGray;
                if (L == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                TextHelper.DrawText(g, GetLine(L), new Vector2(40, 78 + L * 24), TextColor);
            }
        }

        private string GetLine(int LineIndex)
        {
            if (LineIndex == ListCreature.Count)
            {
                return "Cast with " + ListChosenCreature.Count + " of " + MaxCreatures + " creatures";
            }

            string CreatureName = Encounter.GetTurnName(ListCreature[LineIndex]);
            if (!HasCastLine())
            {
                return CreatureName;
            }

            if (ListChosenCreature.Contains(ListCreature[LineIndex]))
            {
                return "[" + (ListChosenCreature.IndexOf(ListCreature[LineIndex]) + 1) + "] " + CreatureName;
            }

            return "[ ] " + CreatureName;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterNamedCreature(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Choice);
        }
    }
}
