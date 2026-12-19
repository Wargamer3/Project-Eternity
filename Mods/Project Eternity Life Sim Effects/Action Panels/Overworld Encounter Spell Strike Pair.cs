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
    /// Chooses the target and the extra damage type of each of the two Strikes of a Strike pair that delivers a spell, then makes both.
    /// The spell's skill chain says what each Strike gains, such as a status bonus to the attack and extra dice of the type chosen for that Strike.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellStrikePair : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell StrikeSpell;
        private readonly UnarmedStrikePair StrikePair;
        private readonly int ActionCost;
        private readonly string StrikePairPath;
        private List<string> ListDamageType;
        private List<PlayerCharacter> ListTarget;
        private PlayerCharacter FirstTarget;
        private string FirstDamageType;
        private bool FirstLethal;
        private bool CanChooseLethal;
        private bool UseLethalDamage;
        private int DamageTypeIndex;

        public ActionPanelOverworldEncounterSpellStrikePair(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, CastableSpell StrikeSpell, UnarmedStrikePair StrikePair, int ActionCost, string StrikePairPath)
            : base("OverworldEncounterSpellStrikePair", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.StrikeSpell = StrikeSpell;
            this.StrikePair = StrikePair;
            this.ActionCost = ActionCost;
            this.StrikePairPath = StrikePairPath;
            ListDamageType = new List<string>();
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            ListDamageType = new List<string>(StrikeSpell.Prepare(StrikeSpell.GetCastRank(), ActionCost, null).ListStrikeDamageType);
            ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Encounter.IsStrikeTarget(Character, Combatant, StrikePair.Attack))
                {
                    ListTarget.Add(Combatant);
                }
            }

            CanChooseLethal = OverworldEncounter.IsNonlethalAttack(Character, StrikePair.Attack);
            FirstTarget = null;
            FirstDamageType = null;
            FirstLethal = false;
            UseLethalDamage = false;
            DamageTypeIndex = 0;
            ActionMenuCursor = 0;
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
            if (ListTarget.Count > 0 && ActiveInputManager.InputLeftPressed())
            {
                DamageTypeIndex = (DamageTypeIndex + ListDamageType.Count - 1) % ListDamageType.Count;
                MapManager.sndSelection.Play();
            }
            else if (ListTarget.Count > 0 && ActiveInputManager.InputRightPressed())
            {
                DamageTypeIndex = (DamageTypeIndex + 1) % ListDamageType.Count;
                MapManager.sndSelection.Play();
            }
            else if (CanChooseLethal && (Owner.KeyPressed(Keys.L) || ActiveInputManager.InputRButtonPressed()))
            {
                UseLethalDamage = !UseLethalDamage;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListTarget.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (ListTarget.Count > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                ConfirmTarget(ListTarget[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        /// <summary>
        /// The first confirmation keeps the target, the damage type and the damage choice of the first Strike. The second one makes both Strikes.
        /// </summary>
        private void ConfirmTarget(PlayerCharacter SelectedTarget)
        {
            if (FirstTarget == null)
            {
                FirstTarget = SelectedTarget;
                FirstDamageType = ListDamageType[DamageTypeIndex];
                FirstLethal = UseLethalDamage;
                UseLethalDamage = false;
                MapManager.sndConfirm.Play();
                return;
            }

            Encounter.UseSpellStrikePair(Character, Capability, StrikeSpell, StrikePair, ActionCost, StrikePairPath, FirstTarget, SelectedTarget, FirstLethal, UseLethalDamage,
                FirstDamageType, ListDamageType[DamageTypeIndex]);

            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellStrikePair(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, StrikeSpell, StrikePair, ActionCost,
                StrikePairPath);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string CapabilityLabel = Capability.Name;
            if (ActionCost < Capability.ActionCost)
            {
                CapabilityLabel = Capability.Name + " (" + ActionCost + ")";
            }

            string Prompt = "Choose the first target";
            if (ListTarget.Count == 0)
            {
                Prompt = "No available targets for this action";
            }
            else if (FirstTarget != null)
            {
                Prompt = "First target: " + FirstTarget.Name + ". Choose the second target";
            }

            if (CanChooseLethal && ListTarget.Count > 0)
            {
                string DamageMode = "Nonlethal";
                if (UseLethalDamage)
                {
                    DamageMode = "Lethal";
                }

                TextHelper.DrawText(g, DamageMode + "   L or right trigger to change", new Vector2(40, 78 + ListTarget.Count * 24), Color.LightGray);
            }

            if (ListTarget.Count > 0)
            {
                string DamageChoice = "Extra damage: " + ListDamageType[DamageTypeIndex] + "   Left/Right to change";
                TextHelper.DrawText(g, DamageChoice, new Vector2(40, 102 + ListTarget.Count * 24), Color.LightGray);
            }

            TextHelper.DrawText(g, CapabilityLabel + "    " + Prompt, new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                Color TextColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                TextHelper.DrawText(g, ListTarget[T].Name, new Vector2(40, 78 + T * 24), TextColor);
            }
        }
    }
}
