using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class OverworldEncounterPanel : ActionPanelLifeSimPlayer
    {
        public readonly OverworldEncounter Encounter;
        public readonly PlayerCharacter Character;

        protected OverworldEncounterPanel(string Name, PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base(Name, Owner, MapManager, Panels, false)
        {
            this.Encounter = Encounter;
            this.Character = Character;
        }

        protected bool IsCurrent()
        {
            return Encounter != null && Encounter.Fight.Acting == Character && Character.CurrentHP > 0 && Encounter.HasHostilePair();
        }

        // The ground point under the cursor, in the frame of the acting character's chunk, whichever chunk the cursor points in.
        protected Vector3 GetCursorGroundForCharacter()
        {
            return CombatFrame.PointForCreature(Character, CursorGround.From(Owner.Cursor.LocalPosition), Owner.Cursor.CurrentMapInfo);
        }

        // The surface point picked, in the frame of the acting character's chunk.
        protected Vector3 GetHitPointForCharacter(ChunkSurfaceHit Hit)
        {
            return CombatFrame.PointForCreature(Character, CursorGround.From(Hit.LocalPosition), Hit.Chunk);
        }

        // Shows the cursor on a point given in the frame of the acting character's chunk.
        protected void PlaceCursorForCharacter(Vector3 Point)
        {
            Owner.Cursor.Place(CombatFrame.FrameOf(Character), CursorGround.From(Point));
        }

        protected override void OnCancelPanel()
        {
            MapManager.sndCancel.Play();
        }
    }

    internal sealed class ActionPanelOverworldEncounterTemporaryHitPoints : OverworldEncounterPanel
    {
        private readonly TemporaryHitPointOffer Offer;

        internal ActionPanelOverworldEncounterTemporaryHitPoints(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterTemporaryHitPoints", Owner, MapManager, Panels, Encounter, Character)
        {
            Offer = Encounter.GetTemporaryHitPointOffer();
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime GameTime)
        {
            if (Offer != Encounter.GetTemporaryHitPointOffer())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                Encounter.ChooseTemporaryHitPoints(Character, false);
                RemoveFromPanelList(this);
            }
            else if (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputDownPressed())
            {
                ActionMenuCursor = 1 - ActionMenuCursor;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                Encounter.ChooseTemporaryHitPoints(Character, ActionMenuCursor == 1);
                RemoveFromPanelList(this);
            }
            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Current = "Keep " + Character.Combat.TempHP + " temporary HP";
            if (Character.Combat.TemporaryHitPointsExpireAtTurnStart)
            {
                Current += " until your next turn";
            }
            string Offered = "Take " + Offer.Amount + " temporary HP";
            if (Offer.ExpiresAtTurnStart)
            {
                Offered += " until your next turn";
            }
            Color CurrentColor = Color.White;
            Color OfferedColor = Color.White;
            if (ActionMenuCursor == 0)
            {
                CurrentColor = Color.Yellow;
            }
            else
            {
                OfferedColor = Color.Yellow;
            }
            TextHelper.DrawText(g, Offer.Source + "    Choose your temporary HP", new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, Current, new Vector2(40, 76), CurrentColor);
            TextHelper.DrawText(g, Offered, new Vector2(40, 100), OfferedColor);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterTemporaryHitPoints(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }

    public class ActionPanelOverworldEncounter : OverworldEncounterMenu
    {
        const int LogTop = 80;
        const int LogHeight = 480;
        const int PromptLeft = 40;
        const int PromptTop = 76;
        const int CardGap = 10;

        private PlayerCharacter PointedHostile;
        // The menu lists what the last action offers for free, as after a hit that lands while the menu is open.
        private bool ListsFreeActionOffer;
        // The round and the actions the character had left when the choices were listed, and whether it could act then.
        private int ListedRound;
        private int ListedActionsLeft;
        private bool CouldAct;
        // The lines that open a list of their own. They stay the same while the menu is open, so each list keeps its cursor.
        private readonly ActionPanelOverworldEncounterGroup UnarmedGroup;
        private readonly ActionPanelOverworldEncounterGroup SpellGroup;
        private readonly ActionPanelOverworldEncounterGroup ManeuverGroup;
        private readonly ActionPanelOverworldEncounterGroup SustainGroup;
        private readonly TurnShortcutBar Shortcuts;
        // The wheel left without a choice while its button was held: it opens again once the button was let go.
        private bool IsWheelKeptClosed;

        public ActionPanelOverworldEncounter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounter", Owner, MapManager, Panels, Encounter, Character)
        {
            Shortcuts = new TurnShortcutBar(Encounter, Character);
            UnarmedGroup = new ActionPanelOverworldEncounterGroup(Owner, MapManager, Panels, Encounter, Character, this, "Unarmed Strikes", "Strike with one of the attacks of your body.");
            SpellGroup = new ActionPanelOverworldEncounterGroup(Owner, MapManager, Panels, Encounter, Character, this, "Spells", "Cast one of the spells you can cast now.");
            ManeuverGroup = new ActionPanelOverworldEncounterGroup(Owner, MapManager, Panels, Encounter, Character, this, "Maneuvers", "Use one of your other actions, such as Grapple, Seek or Step.");
            SustainGroup = new ActionPanelOverworldEncounterGroup(Owner, MapManager, Panels, Encounter, Character, this, "Sustain", "Keep one of your spells going, or use it again.");
        }

        /// <summary>
        /// Lists the choices again once an action of the character is over, when it is offered another for free, and when a new turn follows its last one at once.
        /// Returns true when it did.
        /// </summary>
        public bool RefreshChoices()
        {
            bool CanActNow = Encounter.CanAct(Character);
            bool IsNewMoment = !CouldAct || Encounter.Fight.Round != ListedRound;
            bool HasOtherChoices = Character.Combat.ActionsLeft != ListedActionsLeft || Character.Combat.HasFreeActionOffer() != ListsFreeActionOffer;
            CouldAct = CanActNow;
            if (!CanActNow || (!IsNewMoment && !HasOtherChoices))
            {
                return false;
            }

            OnSelect();
            return true;
        }

        public override void OnSelect()
        {
            ActionPanel PreviousChoice = null;
            if (ActionMenuCursor < ListNextChoice.Count)
            {
                PreviousChoice = ListNextChoice[ActionMenuCursor];
            }

            ListsFreeActionOffer = Character.Combat.HasFreeActionOffer();
            ListedRound = Encounter.Fight.Round;
            ListedActionsLeft = Character.Combat.ActionsLeft;
            CouldAct = Encounter.CanAct(Character);
            ClearChoices();
            Shortcuts.ClearMenu();
            UnarmedGroup.ClearChoices();
            SpellGroup.ClearChoices();
            ManeuverGroup.ClearChoices();
            SustainGroup.ClearChoices();
            if (Character.Combat.ChoosingQuickenedActionLoss)
            {
                AddOption(EncounterOption.KeepRegularAction);
                AddOption(EncounterOption.KeepQuickenedAction);
                ActionMenuCursor = 0;
                KeepCursorReadable();
                return;
            }
            bool AllowsOtherActions = Encounter.Fight.AllowsOtherAction(Character);
            List<EncounterStrikeVariant> ListStrikeVariant = GetStrikeVariants(Encounter, Character);
            List<Weapon> ListUnarmedAttack = Character.UnarmedAttacks.GetWeapons();
            foreach (EncounterStrikeVariant StrikeVariant in ListStrikeVariant)
            {
                ActionPanelOverworldEncounterStrike StrikeLine = new ActionPanelOverworldEncounterStrike(Owner, MapManager, ListActionMenuChoice, Encounter, Character, StrikeVariant);
                EncounterChoiceCard StrikeCard = StrikeLine.CreateCard();
                Shortcuts.AddMenuLine(TurnShortcutBar.GetStrikeKey(Character, StrikeVariant), StrikeLine, StrikeCard);
                if (ListUnarmedAttack.Contains(StrikeVariant.NamedAttack))
                {
                    UnarmedGroup.AddDescribedChoice(StrikeLine, StrikeCard);
                }
                else
                {
                    AddDescribedChoice(StrikeLine, StrikeCard);
                }
            }

            AddGroup(UnarmedGroup);

            if (ListStrikeVariant.Count > 0)
            {
                AddOption(EncounterOption.StrikeSpace);
            }

            if (Encounter.CanUseStride(Character))
            {
                AddOption(EncounterOption.Stride);
            }
            if (Encounter.CanFly(Character))
            {
                AddOption(EncounterOption.Fly);
            }

            AddCapabilityChoices(Encounter.GetCapabilitiesInEncounter(Character));
            foreach (ActiveSpell SustainableSpell in Character.ActiveSpells.GetSustainableSpells())
            {
                if (Encounter.CanSustainSpell(Character, SustainableSpell))
                {
                    AddSustainChoices(SustainableSpell);
                }
            }

            AddGroup(SpellGroup);
            AddGroup(ManeuverGroup);
            AddGroup(SustainGroup);
            if (Character.Combat.ActionsLeft > 0 && AllowsOtherActions && Character.Combat.GetActiveStance() != null)
            {
                AddOption(EncounterOption.DismissStance);
            }
            foreach (ActiveSpell DismissibleSpell in Character.ActiveSpells.GetDismissibleSpells())
            {
                if (Encounter.CanDismissSpell(Character, DismissibleSpell))
                {
                    ActionPanelOverworldEncounterDismiss DismissChoice = new ActionPanelOverworldEncounterDismiss(Owner, MapManager, ListActionMenuChoice, Encounter, Character, DismissibleSpell);
                    AddDescribedChoice(DismissChoice, DismissChoice.CreateCard());
                }
            }

            if (Character.Combat.ActionsLeft > 0 && AllowsOtherActions && Character.Combat.HasShield)
            {
                AddOption(EncounterOption.RaiseShield);
            }
            if (Encounter.HasCriticalSpecialization(Character))
            {
                AddOption(EncounterOption.CriticalSpecialization);
            }
            if (Character.Combat.HasStrikeFortune())
            {
                AddOption(EncounterOption.StrikeFortune);
            }
            PlayerCharacter UncommandedMinion = Encounter.GetUncommandedMinion(Character);
            if (UncommandedMinion != null)
            {
                AddDescribedChoice(new ActionPanelOverworldEncounterMinionAct(Owner, MapManager, ListActionMenuChoice, Encounter, Character, this, UncommandedMinion),
                    EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, UncommandedMinion.Name + " acts on its own now, without being commanded. You cannot command it this turn."));
            }
            // A minion cannot control other creatures.
            if (Character.Combat.Owner == null)
            {
                AddPinnedChoice(new ActionPanelOverworldEncounterOrders(Owner, MapManager, ListActionMenuChoice, Encounter, Character),
                    EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "Give orders to the allies who fight beside you."));
            }
            AddPinnedChoice(new ActionPanelViewLogs(Owner, MapManager, ListActionMenuChoice, Character, Encounter.Fight.Record, null, ActionPanelViewLogs.LogViews.Results),
                EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "Read every roll and result of this fight so far."));
            ActionPanelOverworldEncounterOption EndTurnChoice = new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.EndTurn);
            AddPinnedChoice(EndTurnChoice, EndTurnChoice.CreateCard());

            // Lines come and go above a list the player just used: the cursor stays on its line.
            if (ListNextChoice.Contains(PreviousChoice))
            {
                ActionMenuCursor = ListNextChoice.IndexOf(PreviousChoice);
            }

            KeepCursorReadable();
        }

        private void AddGroup(ActionPanelOverworldEncounterGroup Group)
        {
            if (Group.HasChoices())
            {
                AddDescribedChoice(Group, Group.CreateCard());
            }
        }

        // A line to Sustain the spell, or one for each of its options.
        private void AddSustainChoices(ActiveSpell SustainableSpell)
        {
            List<string> ListSustainChoice = SustainableSpell.GetSustainChoices();
            if (ListSustainChoice.Count == 0)
            {
                ListSustainChoice.Add(string.Empty);
            }

            foreach (string SustainChoice in ListSustainChoice)
            {
                ActionPanelOverworldEncounterSustain SustainLine = new ActionPanelOverworldEncounterSustain(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainableSpell,
                    SustainChoice);
                SustainGroup.AddDescribedChoice(SustainLine, SustainLine.CreateCard());
            }
        }

        // The Strikes the character can make now, as the turn menu lists them: the basic Strike, the other attacks of a battle form, the other attacks of a stance, the weapon
        // in hand when the stance has another attack, the weapon in the other hand, then the attacks of its body. Each is followed by the versions the character can choose.
        public static List<EncounterStrikeVariant> GetStrikeVariants(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            List<EncounterStrikeVariant> ListStrikeVariant = new List<EncounterStrikeVariant>();
            if (!Character.Combat.HasStrikeAction() || !Encounter.Fight.AllowsStrikeAction(Character))
            {
                return ListStrikeVariant;
            }

            Weapon BasicAttack = OverworldEncounter.GetEncounterStrikeWeapon(Character);
            AddVariants(ListStrikeVariant, Character, EncounterStrikeVariant.StrikeSources.Basic, null, BasicAttack, false);

            // A battle form's attacks are the only ones the character can Strike with: its first one is the Strike, the others are listed.
            if (Character.BattleForm.HasForm())
            {
                List<Weapon> ListFormWeapon = Character.BattleForm.GetWeapons();
                for (int W = 1; W < ListFormWeapon.Count; W++)
                {
                    if (Character.Combat.HasStrikeAction(ListFormWeapon[W]))
                    {
                        ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterStrikeVariant.StrikeSources.Named, ListFormWeapon[W], new StrikeChoice()));
                    }
                }

                return ListStrikeVariant;
            }

            CombatStance Stance = Character.Combat.GetActiveStance();
            if (Stance != null)
            {
                AddStanceVariants(ListStrikeVariant, Character, Stance);
            }

            Weapon OtherWeapon = Character.Combat.OtherWeapon;
            if (Character.Combat.IsHoldingWeapon(OtherWeapon) && OtherWeapon != BasicAttack && OtherWeapon != Character.Combat.CurrentWeapon()
                && Character.Combat.AllowsStrike(OtherWeapon) && !HasNamedAttack(ListStrikeVariant, OtherWeapon))
            {
                AddVariants(ListStrikeVariant, Character, EncounterStrikeVariant.StrikeSources.Named, OtherWeapon, OtherWeapon, false);
            }

            // A melee weapon in hand that can be thrown is thrown only when the character chooses to.
            foreach (Weapon HeldWeapon in Character.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && HeldWeapon.CanBeThrown() && Character.Combat.AllowsStrike(HeldWeapon))
                {
                    AddVariants(ListStrikeVariant, Character, EncounterStrikeVariant.StrikeSources.Named, HeldWeapon, HeldWeapon, true);
                }
            }

            // The attacks of the character's body, but the one its basic Strike or its stance already makes.
            foreach (Weapon UnarmedAttack in Character.UnarmedAttacks.GetWeapons())
            {
                if (UnarmedAttack != BasicAttack && !HasNamedAttack(ListStrikeVariant, UnarmedAttack))
                {
                    AddVariants(ListStrikeVariant, Character, EncounterStrikeVariant.StrikeSources.Named, UnarmedAttack, UnarmedAttack, false);
                }
            }

            return ListStrikeVariant;
        }

        // The Strike or the throw with the attack, then the versions the character can choose instead: to fire all its barrels, to kill with an attack that usually knocks out,
        // and each other type of damage of a versatile weapon. None when the only action left can't Strike with the attack, as that of another weapon that is swift.
        private static void AddVariants(List<EncounterStrikeVariant> ListStrikeVariant, PlayerCharacter Character, EncounterStrikeVariant.StrikeSources Source, Weapon NamedAttack,
            Weapon Attack, bool ThrowsWeapon)
        {
            if (!Character.Combat.HasStrikeAction(Attack) || !Character.Combat.AllowsStrike(Attack))
            {
                return;
            }

            List<string> ListDamageType = new List<string>();
            ListDamageType.Add(string.Empty);
            ListDamageType.AddRange(PracticeMath.GetVersatileTypes(Character, Attack));
            bool IsNonlethal = OverworldEncounter.IsNonlethalAttack(Character, Attack);
            foreach (string DamageType in ListDamageType)
            {
                ListStrikeVariant.Add(new EncounterStrikeVariant(Source, NamedAttack, new StrikeChoice(false, DamageType, ThrowsWeapon, false)));
                if (Attack != null && !ThrowsWeapon && Attack.Load.CanFireAllBarrels())
                {
                    ListStrikeVariant.Add(new EncounterStrikeVariant(Source, NamedAttack, new StrikeChoice(false, DamageType, false, true)));
                }

                if (IsNonlethal)
                {
                    ListStrikeVariant.Add(new EncounterStrikeVariant(Source, NamedAttack, new StrikeChoice(true, DamageType, ThrowsWeapon, false)));
                }
            }
        }

        private static bool HasNamedAttack(List<EncounterStrikeVariant> ListStrikeVariant, Weapon Attack)
        {
            foreach (EncounterStrikeVariant ListedVariant in ListStrikeVariant)
            {
                if (ListedVariant.NamedAttack == Attack)
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddStanceVariants(List<EncounterStrikeVariant> ListStrikeVariant, PlayerCharacter Character, CombatStance Stance)
        {
            Weapon DefaultAttack = Stance.GetStrikeWeapon(Character);
            foreach (Weapon StanceWeapon in Character.Combat.GetStanceWeapons())
            {
                if (StanceWeapon != DefaultAttack)
                {
                    AddVariants(ListStrikeVariant, Character, EncounterStrikeVariant.StrikeSources.Named, StanceWeapon, StanceWeapon, false);
                }
            }

            Weapon Equipped = Character.Combat.CurrentWeapon();
            if (!Stance.RestrictsStrikes && Equipped != null && Equipped != Stance.GetStrikeWeapon(Character))
            {
                AddVariants(ListStrikeVariant, Character, EncounterStrikeVariant.StrikeSources.Equipped, null, Equipped, false);
            }
        }

        private void AddOption(EncounterOption Option)
        {
            ActionPanelOverworldEncounterOption Choice = new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Option);
            EncounterChoiceCard OptionCard = Choice.CreateCard();
            Shortcuts.AddMenuLine(Option.ToString(), Choice, OptionCard);
            AddDescribedChoice(Choice, OptionCard);
        }

        private void AddCapabilityChoices(List<CharacterCapability> ListCapability)
        {
            foreach (CharacterCapability ActiveCapability in ListCapability)
            {
                ActionPanelOverworldEncounterGroup CapabilityGroup = ManeuverGroup;
                if (Character.Combat.CastsSpell(ActiveCapability))
                {
                    CapabilityGroup = SpellGroup;
                }

                ActiveCapability.Init(Character.SharedMapContex);
                // A spell that only lacks the weapon its Strikes need stays in the list, grayed out with what it needs.
                string ActionError = Character.Combat.GetSpellActionError(ActiveCapability);
                foreach (ActionEffect ActiveEffect in ActiveCapability.ListActionEffect)
                {
                    if (ActionError.Length > 0 || ActiveEffect.CanActivate(ActiveCapability))
                    {
                        ActionPanelOverworldEncounterCapability Choice = new ActionPanelOverworldEncounterCapability(Owner, MapManager, ListActionMenuChoice, Encounter, Character, this,
                            ActiveCapability, ActiveEffect, ActionError);
                        EncounterChoiceCard CapabilityCard = Choice.CreateCard();
                        Shortcuts.AddMenuLine(ActionShortcuts.GetKey(ActiveCapability), Choice, CapabilityCard);
                        CapabilityGroup.AddDescribedChoice(Choice, CapabilityCard);
                    }
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            RefreshChoices();
            Owner.Session.WatchFight(Character);
            if (IsWheelAsked())
            {
                OpenWheel();
                Owner.EndKeys();
                return;
            }

            AddRanges(Encounter, Character, MapManager, OverworldEncounter.GetEncounterStrikeWeapon(Character));
            PointedHostile = null;
            if (Character.Combat.HasStrikeAction() && !Character.Combat.ChoosingQuickenedActionLoss && !IsMenuPointed())
            {
                PointedHostile = EncounterPointer.GetPointedHostile(Encounter, Character, Owner);
            }

            if (PointedHostile != null && MouseHelper.InputLeftButtonPressed())
            {
                // Clicking a hostile strikes it with the basic Strike, as the Strike line of the menu does.
                Encounter.TryStrike(Character, PointedHostile);
                MapManager.sndConfirm.Play();
                OnSelect();
            }
            else
            {
                NavigateThroughShownChoices();
                ConfirmShownChoice();
            }

            Owner.EndKeys();
        }

        // The player holds the button of the wheel, or wants to choose what the wheel holds.
        public bool IsWheelAsked()
        {
            if (Character.Combat.ChoosingQuickenedActionLoss)
            {
                return false;
            }

            bool IsHeld = Owner.ReadWheelInput().IsHeld;
            if (!IsHeld)
            {
                IsWheelKeptClosed = false;
            }

            return (IsHeld && !IsWheelKeptClosed) || Owner.ShortcutChoicePressed();
        }

        public void OpenWheel()
        {
            if (Owner.ShortcutChoicePressed())
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterTurnShortcuts(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Shortcuts));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterWheel(Owner, MapManager, ListActionMenuChoice, Encounter, Character, this, Shortcuts));
            }
        }

        // Until its button is let go.
        public void KeepWheelClosed()
        {
            IsWheelKeptClosed = true;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounter(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Click an enemy to Strike it, or Up/Down and Enter.    Strike, Stride and Raise Shield use 1 action. The turn ends when none are left.";
            if (Character.Combat.ChoosingQuickenedActionLoss)
            {
                Prompt = "You lost actions. Choose which type of action to keep.";
            }
            else if (Owner.HasPad())
            {
                Prompt += "    Hold RB for the wheel of your shortcuts, or press Back to choose them.";
            }

            DrawTurn(g, this, Prompt);
            if (PointedHostile != null && Owner.Camera != null)
            {
                DrawPointedHostile(g, Encounter, Character, PointedHostile, Owner.Camera, MapManager, OverworldEncounter.GetEncounterStrikeWeapon(Character),
                    new StrikeChoice());
            }
        }

        // The turn in the player's pane: the log, the prompt, this menu, the list opened beside it when OpenMenu is one, and at the bottom the resources and what the
        // highlighted choice of OpenMenu does. The log leaves its place to the card under it and to a list that reaches it.
        public void DrawTurn(CustomSpriteBatch g, OverworldEncounterMenu OpenMenu, string Prompt)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            int LogLeft = EncounterLogText.GetLeft(Pane.Width);
            int LogBottom = LogTop + LogHeight;
            EncounterResourceBar.Draw(g, Character);
            if (OpenMenu.HasHighlightedCard())
            {
                EncounterChoiceCard HighlightedCard = OpenMenu.GetHighlightedCard();
                string HighlightedName = OpenMenu.GetHighlightedName();
                int CardLeft = Math.Max(OpenMenu.GetMenuRight(), HealthBars.RosterRight) + CardGap;
                Rectangle CardBounds = HighlightedCard.GetBounds(HighlightedName, CardLeft, Pane.Width, Pane.Height);
                HighlightedCard.Draw(g, HighlightedName, CardBounds);
                if (CardBounds.Right > LogLeft)
                {
                    LogBottom = Math.Min(LogBottom, CardBounds.Y - CardGap);
                }
            }

            if (OpenMenu.GetMenuRight() < LogLeft)
            {
                EncounterLogText.Draw(g, Encounter.Fight, LogTop, LogBottom - LogTop);
            }

            List<string> ListPromptLine = TextHelper.FitToWidth(TextHelper.fntShadowFont, Prompt, LogLeft - PromptLeft * 2);
            for (int L = 0; L < ListPromptLine.Count; L++)
            {
                TextHelper.DrawText(g, ListPromptLine[L], new Vector2(PromptLeft, PromptTop + L * TextHelper.fntShadowFont.LineSpacing), Color.LightGray);
            }

            DrawShownChoices(g);
            if (OpenMenu != this)
            {
                OpenMenu.DrawShownChoices(g);
            }
        }

        // The absolute point under the combatant's feet. WorldMatrix holds the chunk-local position during updates and the rendered body only while drawing, so it is not read here.
        public static Vector3 GetRingCenter(PlayerCharacter Character)
        {
            return ChunkOrigin.ModelWorld(Character.Position, ChunkOrigin.Shift(Character.SharedMapContex.CurrentMapInfo));
        }

        // Rings on the ground around the combatant: where its Strike reaches, and how far a Stride takes it.
        public static void AddRanges(OverworldEncounter Encounter, PlayerCharacter Character, NavMapGameManager MapManager, Weapon Attack)
        {
            Vector3 Feet = GetRingCenter(Character);
            if (Character.Combat.ActionsLeft > 0 && Encounter.CanUseStride(Character))
            {
                MapManager.AddGroundRing(Feet, PracticeMath.ToUnits(PracticeMath.LandSpeedFeet(Character)), 2f, new Color(120, 190, 255, 150));
            }
            if (Attack != null && Character.Combat.ActionsLeft > 0)
            {
                MapManager.AddGroundRing(Feet, Encounter.GetStrikeRange(Character, Attack), 3f, new Color(255, 80, 60, 200));
            }
        }

        // A column under the hostile the mouse points at and, beside the mouse, what a click does to it and what the side of the combatant recalled about it.
        public static void DrawPointedHostile(CustomSpriteBatch g, OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target, Camera3D Camera, NavMapGameManager MapManager,
            Weapon Attack, StrikeChoice Choice)
        {
            MapManager.DrawCursorColumn(g, Camera, GetRingCenter(Target));
            float DistanceFeet = CombatFrame.Distance(Character, Target) / PracticeMath.ToUnits(1f);
            string Line = "Strike " + Encounter.GetTurnName(Target) + "    " + Target.CurrentHP + "/" + Target.MaxHP + " HP    " + DistanceFeet.ToString("0.0") + " ft";
            Color LineColor = Color.Yellow;
            if (!Encounter.IsStrikeTarget(Character, Target, Attack, Choice))
            {
                Line = Encounter.GetTurnName(Target) + " is out of reach (" + DistanceFeet.ToString("0.0") + " ft). Stride closer first.";
                LineColor = Color.OrangeRed;
            }

            EncounterPointer.DrawBesideMouse(g, Line, LineColor);
            EncounterPointer.DrawUnderMouseText(g, Encounter.Fight.Knowledge.GetFacts(Character.Combat.Side, Target), Color.LightSkyBlue);
        }
    }

    public enum EncounterOption
    {
        Stride, RaiseShield, EndTurn, CriticalSpecialization, StrikeFortune, DismissStance, Fly, FreeStance, DeclineFreeActions, KeepRegularAction, KeepQuickenedAction, StrikeSpace
    }

    public class ActionPanelOverworldEncounterOption : OverworldEncounterPanel
    {
        private readonly EncounterOption Option;
        private readonly CharacterCapability Capability;

        public ActionPanelOverworldEncounterOption(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            EncounterOption Option, CharacterCapability Capability = null)
            : base("OverworldEncounterOption", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Option = Option;
            this.Capability = Capability;
        }

        public override void OnSelect()
        {
            if (Option == EncounterOption.FreeStance)
            {
                bool Chosen = Encounter.ChooseFreeStance(Character, Capability);
                RemoveFromPanelList(this);
                if (!Chosen && ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().OnSelect();
                }
                return;
            }
            if (Option == EncounterOption.DeclineFreeActions)
            {
                Encounter.DeclineFreeActions(Character);
                RemoveFromPanelList(this);
                return;
            }
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                return;
            }

            if (Option == EncounterOption.KeepRegularAction || Option == EncounterOption.KeepQuickenedAction)
            {
                Encounter.ChooseQuickenedActionToKeep(Character, Option == EncounterOption.KeepQuickenedAction);
                RemoveFromPanelList(this);
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().OnSelect();
                }
                return;
            }

            if (Option == EncounterOption.Stride)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterStride(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
                RemoveFromPanelList(this);
                return;
            }

            if (Option == EncounterOption.Fly)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterFly(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
                RemoveFromPanelList(this);
                return;
            }

            if (Option == EncounterOption.DismissStance)
            {
                Encounter.DismissStance(Character);
                RemoveFromPanelList(this);
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().OnSelect();
                }
                return;
            }

            if (Option == EncounterOption.StrikeSpace)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterStrikeSpace(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
                RemoveFromPanelList(this);
                return;
            }

            if (Option == EncounterOption.RaiseShield)
            {
                Encounter.TryRaiseShield(Character);
            }
            else if (Option == EncounterOption.CriticalSpecialization)
            {
                Character.Combat.UseCriticalSpecialization = !Character.Combat.UseCriticalSpecialization;
            }
            else if (Option == EncounterOption.StrikeFortune)
            {
                Character.Combat.UseStrikeFortune = !Character.Combat.UseStrikeFortune;
            }
            else
            {
                Encounter.EndTurn(Character);
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Option, Capability);
        }

        // What the option costs and does, for the bottom of the turn menu.
        public EncounterChoiceCard CreateCard()
        {
            switch (Option)
            {
                case EncounterOption.StrikeSpace:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, OverworldEncounter.GetEncounterStrikeWeapon(Character), new StrikeChoice(),
                        "Strike the space where you think a creature you can't detect is. A wrong space, the DC 11 flat check or the roll all read as a miss.");

                case EncounterOption.Stride:
                    CreatureAction StrideAction = CreatureAction.CreateMove(Character, NamedAction.StrideName, CreatureAction.Scopes.Whole);
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1,
                        KnownSpellTriggers.GetWarning(Encounter.Fight, StrideAction) + "Move up to your Speed of " + PracticeMath.LandSpeedFeet(Character) + " ft. Enemies whose reach you move through may react.");

                case EncounterOption.Fly:
                    CreatureAction FlyAction = CreatureAction.CreateMove(Character, "Fly", CreatureAction.Scopes.Whole);
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1,
                        KnownSpellTriggers.GetWarning(Encounter.Fight, FlyAction) + "Fly up to your fly Speed of " + OverworldEncounter.GetFlySpeedFeet(Character) + " ft.");

                case EncounterOption.RaiseShield:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1,
                        KnownSpellTriggers.GetWarning(Encounter.Fight, CreatureAction.CreateShieldRaise(Character)) + "Raise your shield: its bonus adds to your AC until the start of your next turn.");

                case EncounterOption.DismissStance:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, "Leave your current stance and the attacks it gives.");

                case EncounterOption.CriticalSpecialization:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "When on, your critical hits also apply your weapon's critical specialization effect.");

                case EncounterOption.StrikeFortune:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "When on, a low die roll on the first Strike of your turn is raised.");

                case EncounterOption.KeepRegularAction:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "You lost actions: keep a regular action, which any action can use.");

                case EncounterOption.KeepQuickenedAction:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "You lost actions: keep the quickened action, which only its own uses accept.");

                case EncounterOption.DeclineFreeActions:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "Use no free action.");

                case EncounterOption.FreeStance:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, Capability.Description);

                default:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "End your turn. Actions you have not used are lost.");
            }
        }

        public override string ToString()
        {
            switch (Option)
            {

                case EncounterOption.DeclineFreeActions:
                    return "Decline";

                case EncounterOption.FreeStance:
                    return Capability.Name;

                case EncounterOption.DismissStance:
                    return "Dismiss Stance";

                case EncounterOption.Stride:
                    return "Stride";

                case EncounterOption.KeepRegularAction:
                    return "Keep a regular action";

                case EncounterOption.KeepQuickenedAction:
                    return "Keep the quickened action";

                case EncounterOption.Fly:
                    return "Fly (" + OverworldEncounter.GetFlySpeedFeet(Character) + " ft.)";

                case EncounterOption.RaiseShield:
                    return "Raise Shield";

                case EncounterOption.StrikeSpace:
                    return "Strike a Space";

                case EncounterOption.CriticalSpecialization:
                    if (Character.Combat.UseCriticalSpecialization)
                    {
                        return "Critical Specialization On";
                    }
                    return "Critical Specialization Off";

                case EncounterOption.StrikeFortune:
                    if (Character.Combat.UseStrikeFortune)
                    {
                        return "Strike Fortune On";
                    }
                    return "Strike Fortune Off";

                default:
                    return "End Turn";
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public sealed class ActionPanelOverworldEncounterWeapon : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly EncounterWeaponAction ActionRules;
        private List<EncounterWeaponTarget> ListTarget;

        public ActionPanelOverworldEncounterWeapon(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, EncounterWeaponAction ActionRules)
            : base("OverworldEncounterWeapon", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ActionRules = ActionRules;
            ListTarget = new List<EncounterWeaponTarget>();
        }

        public override void OnSelect()
        {
            ListTarget = Encounter.GetWeaponActionTargets(Character, Capability, ActionRules);
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListTarget.Count - 1));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || ListTarget.Count == 0 || Owner.CancelPressed())
            {
                CloseChoice();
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
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (Encounter.UseWeaponAction(Character, Capability, ActionRules, ListTarget[ActionMenuCursor]))
                {
                    CloseChoice();
                }
                else
                {
                    OnSelect();
                }
            }
            Owner.EndKeys();
        }

        private void CloseChoice()
        {
            RemoveFromPanelList(this);
            if (IsCurrent() && ListActionMenuChoice.HasMainPanel)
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
            return new ActionPanelOverworldEncounterWeapon(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ActionRules);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Capability.Name + " (" + Capability.ActionCost + ")   Choose a weapon", new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                Color ChoiceColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    ChoiceColor = Color.Yellow;
                }
                TextHelper.DrawText(g, ListTarget[T].ToString(), new Vector2(40, 72 + T * 24), ChoiceColor);
            }
        }
    }

    public sealed class ActionPanelOverworldEncounterDisplacement : OverworldEncounterPanel
    {
        private bool HasDestination;

        public ActionPanelOverworldEncounterDisplacement(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterDisplacement", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            Owner.Session.WatchFight(Encounter.DisplacementChooser());
        }

        public override void DoUpdate(GameTime gameTime)
        {
            bool CanChoose = Encounter.HasDisplacementChoice() && Character.CurrentHP > 0 && Encounter.HasHostilePair();
            if (!CanChoose || Owner.CancelPressed())
            {
                CloseChoice();
                Owner.EndKeys();
                return;
            }

            bool Following = Encounter.IsFollowingDisplacement();
            if (!Following && PointCursor())
            {
                HasDestination = true;
            }
            if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (Following)
                {
                    if (Encounter.FollowCombatDisplacement(Character))
                    {
                        CloseChoice();
                    }
                    else
                    {
                        Encounter.Fight.LastResult = "The follow-up Stride is blocked.";
                    }
                }
                else if (HasDestination)
                {
                    if (Encounter.UseCombatDisplacement(CursorGround.From(Owner.Cursor.LocalPosition), Owner.Cursor.CurrentMapInfo))
                    {
                        // The Stride after the creature is asked again by the encounter, once what moved the creature is over.
                        ClosePanel();
                    }
                    else
                    {
                        Encounter.Fight.LastResult = "Choose a clear destination for the movement.";
                    }
                }
            }
            Owner.EndKeys();
        }

        private void CloseChoice()
        {
            Encounter.ClearDisplacementChoice();
            ClosePanel();
        }

        private void ClosePanel()
        {
            RemoveFromPanelList(this);
            if (IsCurrent() && ListActionMenuChoice.HasMainPanel)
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
            return new ActionPanelOverworldEncounterDisplacement(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }

        public override string ToString()
        {
            if (Encounter.IsFollowingDisplacement())
            {
                return "Confirm to Stride after the target, or cancel.";
            }
            if (Encounter.IsChoosingPushDistance())
            {
                return "Aim along the push to choose the distance.";
            }
            if (Encounter.IsChoosingDirectedDisplacement())
            {
                return "Aim away from the thrower to choose a landing direction and distance.";
            }
            return Encounter.DisplacementChooser().Name + " chooses a destination, or cancels.";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, ToString(), new Vector2(40, 70), Color.LightGray);
        }
    }

    public class ActionPanelOverworldEncounterStride : OverworldEncounterPanel
    {
        const int LogHeight = 480;

        private readonly CharacterCapability MovementCapability;
        private readonly bool UsesGrantedStride;
        private readonly EncounterWallRun WallRunRules;
        private readonly bool UsesWallRun;
        private bool HasDestination;
        private Vector3 DestinationNormal;
        private readonly StridePathPreview PathPreview;

        public ActionPanelOverworldEncounterStride(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability MovementCapability = null, bool UsesGrantedStride = false, EncounterWallRun WallRunRules = null)
            : base("OverworldEncounterStride", Owner, MapManager, Panels, Encounter, Character)
        {
            this.MovementCapability = MovementCapability;
            this.UsesGrantedStride = UsesGrantedStride;
            this.WallRunRules = WallRunRules;
            UsesWallRun = WallRunRules != null;
            PathPreview = new StridePathPreview(MapManager, Encounter, Character, UsesGrantedStride);
        }

        public override void OnSelect()
        {
            Encounter.Fight.LastResult = "Choose a destination for Stride.";
            if (UsesGrantedStride)
            {
                Encounter.Fight.LastResult = "Choose a destination within " + Character.Combat.GrantedStrideFeet + " feet.";
            }
            if (UsesWallRun)
            {
                Encounter.Fight.LastResult = "Choose a wall or ground destination within your Speed.";
            }
        }

        protected override bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            if (UsesWallRun || Character.Combat.TemporaryStrideSupport)
            {
                return TraversalSurfaces.Pick(MapManager.UpdatedMaps, Ray, Distance, UsesWallRun && Character.Combat.TemporaryStrideSupport, out Hit);
            }
            return base.PickPointerTarget(Ray, Distance, ConstructionFloor, Solids, out Hit);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            int StrideFeet = PracticeMath.LandSpeedFeet(Character);
            if (UsesGrantedStride)
            {
                StrideFeet = Character.Combat.GrantedStrideFeet;
            }
            MapManager.AddGroundRing(ActionPanelOverworldEncounter.GetRingCenter(Character), PracticeMath.ToUnits(StrideFeet), 2f, new Color(120, 190, 255, 150));
            if (UsesWallRun)
            {
                if (ReadPointerTarget(null, true, out ChunkSurfaceHit Hit))
                {
                    Owner.Cursor.Place(Hit.Chunk, Hit.LocalPosition);
                    DestinationNormal = CursorGround.From(Hit.Normal);
                    HasDestination = true;
                }
            }
            else if (PointCursor())
            {
                HasDestination = true;
            }

            if (HasDestination && !UsesWallRun)
            {
                PathPreview.Show(GetCursorGroundForCharacter());
            }
            else
            {
                PathPreview.Clear();
            }

            if (Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                if (UsesGrantedStride)
                {
                    Character.Combat.GrantedStrideFeet = 0;
                    if (ListActionMenuChoice.HasMainPanel)
                    {
                        ListActionMenuChoice.Last().OnSelect();
                    }
                }
            }
            else if (HasDestination && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed() || Owner.IsPaneClicked()))
            {
                Vector3 Destination = GetCursorGroundForCharacter();
                if (UsesGrantedStride)
                {
                    if (Encounter.UseGrantedStride(Character, Destination))
                    {
                        RemoveFromPanelList(this);
                        if (ListActionMenuChoice.HasMainPanel)
                        {
                            ListActionMenuChoice.Last().OnSelect();
                        }
                    }
                }
                else if (UsesWallRun)
                {
                    if (Encounter.UseWallRun(Character, MovementCapability, WallRunRules, Destination, DestinationNormal))
                    {
                        RemoveFromPanelList(this);
                    }
                }
                else
                {
                    Encounter.TryStride(Character, Destination);
                    RemoveFromPanelList(this);
                }
            }

            Owner.EndKeys();
        }

        // Beside the mouse: how far the walk to the pointed destination goes, or how far that wall is.
        private void DrawPathDistance(CustomSpriteBatch g)
        {
            if (!UsesWallRun)
            {
                if (PathPreview.HasPlannedPath)
                {
                    PathPreview.DrawDistance(g, "Stride");
                }

                return;
            }

            float DistanceFeet = Vector3.Distance(Character.Position, CursorGround.From(Owner.Cursor.LocalPosition)) / PracticeMath.ToUnits(1f);
            Color DistanceColor = Color.White;
            if (DistanceFeet > PracticeMath.LandSpeedFeet(Character))
            {
                DistanceColor = Color.OrangeRed;
            }

            EncounterPointer.DrawBesideMouse(g, Math.Round(DistanceFeet) + " ft, Speed " + PracticeMath.LandSpeedFeet(Character) + " ft", DistanceColor);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterStride(Owner, MapManager, ListActionMenuChoice, Encounter, Character, MovementCapability, UsesGrantedStride, WallRunRules);
        }

        public override string ToString()
        {
            if (UsesGrantedStride)
            {
                return "Free Stride (" + Character.Combat.GrantedStrideFeet + " ft.)";
            }
            return "Choose Stride destination";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Point the mouse at the ground. Click or Enter moves there. Screen edges, middle drag or WASD pan; right drag turns; wheel zooms. Escape or right click returns.", new Vector2(40, 48), Color.LightGray);
            if (HasDestination && Owner.Camera != null)
            {
                MapManager.DrawCursorColumn(g, Owner.Camera, Owner.Cursor.WorldPosition);
                DrawPathDistance(g);
            }
            EncounterLogText.Draw(g, Encounter.Fight, 80, LogHeight);
        }
    }
}
