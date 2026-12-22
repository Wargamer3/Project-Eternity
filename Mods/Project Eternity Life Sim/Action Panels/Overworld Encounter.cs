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
        // The lines that open a list of their own. They stay the same while the menu is open, so each list keeps its cursor.
        private readonly ActionPanelOverworldEncounterGroup SpellGroup;
        private readonly ActionPanelOverworldEncounterGroup ManeuverGroup;
        private readonly ActionPanelOverworldEncounterGroup SustainGroup;

        public ActionPanelOverworldEncounter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounter", Owner, MapManager, Panels, Encounter, Character)
        {
            SpellGroup = new ActionPanelOverworldEncounterGroup(Owner, MapManager, Panels, Encounter, Character, this, "Spells", "Cast one of the spells you can cast now.");
            ManeuverGroup = new ActionPanelOverworldEncounterGroup(Owner, MapManager, Panels, Encounter, Character, this, "Maneuvers", "Use one of your other actions, such as Grapple, Seek or Step.");
            SustainGroup = new ActionPanelOverworldEncounterGroup(Owner, MapManager, Panels, Encounter, Character, this, "Sustain", "Keep one of your spells going, or use it again.");
        }

        public override void OnSelect()
        {
            ActionPanel PreviousChoice = null;
            if (ActionMenuCursor < ListNextChoice.Count)
            {
                PreviousChoice = ListNextChoice[ActionMenuCursor];
            }

            ClearChoices();
            SpellGroup.ClearChoices();
            ManeuverGroup.ClearChoices();
            SustainGroup.ClearChoices();
            if (Character.Combat.ChoosingQuickenedActionLoss)
            {
                AddOption(EncounterOption.KeepRegularAction, null);
                AddOption(EncounterOption.KeepQuickenedAction, null);
                ActionMenuCursor = 0;
                KeepCursorReadable();
                return;
            }
            bool AllowsOtherActions = Encounter.Fight.AllowsOtherAction(Character);
            List<EncounterStrikeVariant> ListStrikeVariant = GetStrikeVariants(Encounter, Character);
            foreach (EncounterStrikeVariant StrikeVariant in ListStrikeVariant)
            {
                AddOption(StrikeVariant.Option, StrikeVariant.StanceWeapon);
            }

            if (ListStrikeVariant.Count > 0)
            {
                AddOption(EncounterOption.StrikeSpace, null);
            }

            if (Encounter.CanUseStride(Character))
            {
                AddOption(EncounterOption.Stride, null);
            }
            if (Encounter.CanFly(Character))
            {
                AddOption(EncounterOption.Fly, null);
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
                AddOption(EncounterOption.DismissStance, null);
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
                AddOption(EncounterOption.RaiseShield, null);
            }
            if (Character.Combat.ActionsLeft > 0 && AllowsOtherActions && Encounter.NeedsReload(Character, Character.Combat.CurrentWeapon()))
            {
                AddOption(EncounterOption.Reload, null);
            }
            if (Encounter.HasCriticalSpecialization(Character))
            {
                AddOption(EncounterOption.CriticalSpecialization, null);
            }
            if (Character.Combat.HasStrikeFortune())
            {
                AddOption(EncounterOption.StrikeFortune, null);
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
            ActionPanelOverworldEncounterOption EndTurnChoice = CreateOption(EncounterOption.EndTurn, null);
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
            List<string> ListSustainChoice = new List<string>(SustainableSpell.SustainRules.ListChoice);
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

        // The Strikes the character can make now, as the turn menu lists them: the basic Strike and its lethal version, the other attacks of a battle form,
        // the other attacks of a stance and their lethal versions, then the weapon in hand when the stance has another attack.
        public static List<EncounterStrikeVariant> GetStrikeVariants(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            List<EncounterStrikeVariant> ListStrikeVariant = new List<EncounterStrikeVariant>();
            if (!Character.Combat.HasStrikeAction() || !Encounter.Fight.AllowsStrikeAction(Character))
            {
                return ListStrikeVariant;
            }

            ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterOption.Strike, null));
            if (Encounter.HasNonlethalStrike(Character))
            {
                ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterOption.LethalStrike, null));
            }

            // A battle form's attacks are the only ones the character can Strike with: its first one is the Strike, the others are listed.
            if (Character.BattleForm.HasForm())
            {
                List<Weapon> ListFormWeapon = Character.BattleForm.GetWeapons();
                for (int W = 1; W < ListFormWeapon.Count; W++)
                {
                    ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterOption.StanceStrike, ListFormWeapon[W]));
                }

                return ListStrikeVariant;
            }

            CombatStance Stance = Character.Combat.GetActiveStance();
            if (Stance == null)
            {
                return ListStrikeVariant;
            }

            if (Stance.ListComponent != null)
            {
                Weapon DefaultAttack = Stance.GetStrikeWeapon(Character);
                foreach (Weapon StanceWeapon in Character.Combat.GetStanceWeapons())
                {
                    if (StanceWeapon != DefaultAttack)
                    {
                        ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterOption.StanceStrike, StanceWeapon));
                        if (OverworldEncounter.IsNonlethalAttack(Character, StanceWeapon))
                        {
                            ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterOption.LethalStanceStrike, StanceWeapon));
                        }
                    }
                }
            }

            Weapon Equipped = Character.Combat.CurrentWeapon();
            if (!Stance.RestrictsStrikes && Equipped != null && Equipped != Stance.GetStrikeWeapon(Character))
            {
                ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterOption.EquippedStrike, null));
                if (OverworldEncounter.IsNonlethalAttack(Character, Equipped))
                {
                    ListStrikeVariant.Add(new EncounterStrikeVariant(EncounterOption.LethalEquippedStrike, null));
                }
            }

            return ListStrikeVariant;
        }

        private ActionPanelOverworldEncounterOption CreateOption(EncounterOption Option, Weapon StanceWeapon)
        {
            return new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Option, null, StanceWeapon);
        }

        private void AddOption(EncounterOption Option, Weapon StanceWeapon)
        {
            ActionPanelOverworldEncounterOption Choice = CreateOption(Option, StanceWeapon);
            AddDescribedChoice(Choice, Choice.CreateCard());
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
                foreach (ActionEffect ActiveEffect in ActiveCapability.ListActionEffect)
                {
                    if (ActiveEffect.CanActivate(ActiveCapability))
                    {
                        ActionPanelOverworldEncounterCapability Choice = new ActionPanelOverworldEncounterCapability(Owner, MapManager, ListActionMenuChoice, Encounter, Character, this,
                            ActiveCapability, ActiveEffect);
                        CapabilityGroup.AddDescribedChoice(Choice, Choice.CreateCard());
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

            Owner.Session.WatchFight(Character);
            AddRanges(Encounter, Character, MapManager, OverworldEncounter.GetEncounterStrikeWeapon(Character));
            PointedHostile = null;
            if (Character.Combat.HasStrikeAction() && !Character.Combat.ChoosingQuickenedActionLoss && !IsMenuPointed())
            {
                PointedHostile = EncounterPointer.GetPointedHostile(Encounter, Character, Owner);
            }

            if (PointedHostile != null && MouseHelper.InputLeftButtonPressed())
            {
                // Clicking a hostile strikes it with the basic Strike, as the Strike line of the menu does.
                Encounter.TryStrike(Character, PointedHostile, false);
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

            DrawTurn(g, this, Prompt);
            if (PointedHostile != null && Owner.Camera != null)
            {
                DrawPointedHostile(g, Encounter, Character, PointedHostile, Owner.Camera, MapManager, OverworldEncounter.GetEncounterStrikeWeapon(Character));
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

        // A column under the hostile the mouse points at and, beside the mouse, what a click does to it.
        public static void DrawPointedHostile(CustomSpriteBatch g, OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target, Camera3D Camera, NavMapGameManager MapManager,
            Weapon Attack)
        {
            MapManager.DrawCursorColumn(g, Camera, GetRingCenter(Target));
            float DistanceFeet = CombatFrame.Distance(Character, Target) / PracticeMath.ToUnits(1f);
            string Line = "Strike " + Encounter.GetTurnName(Target) + "    " + Target.CurrentHP + "/" + Target.MaxHP + " HP    " + DistanceFeet.ToString("0.0") + " ft";
            Color LineColor = Color.Yellow;
            if (!Encounter.IsStrikeTarget(Character, Target, Attack))
            {
                Line = Encounter.GetTurnName(Target) + " is out of reach (" + DistanceFeet.ToString("0.0") + " ft). Stride closer first.";
                LineColor = Color.OrangeRed;
            }

            EncounterPointer.DrawBesideMouse(g, Line, LineColor);
        }
    }

    public enum EncounterOption
    {
        Strike, Stride, RaiseShield, EndTurn, LethalStrike, CriticalSpecialization, StrikeFortune,
        DismissStance, EquippedStrike, LethalEquippedStrike, Fly, FreeStance, KeepRegularAction, KeepQuickenedAction,
        StanceStrike, LethalStanceStrike, Reload, StrikeSpace
    }

    public class ActionPanelOverworldEncounterOption : OverworldEncounterPanel
    {
        private readonly EncounterOption Option;
        private readonly CharacterCapability Capability;
        private readonly Weapon StanceWeapon;

        public ActionPanelOverworldEncounterOption(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            EncounterOption Option, CharacterCapability Capability = null)
            : this(Owner, MapManager, Panels, Encounter, Character, Option, Capability, null)
        {
        }

        public ActionPanelOverworldEncounterOption(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            EncounterOption Option, CharacterCapability Capability, Weapon StanceWeapon)
            : base("OverworldEncounterOption", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Option = Option;
            this.Capability = Capability;
            this.StanceWeapon = StanceWeapon;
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

            if (Option == EncounterOption.Strike || Option == EncounterOption.LethalStrike || Option == EncounterOption.EquippedStrike || Option == EncounterOption.LethalEquippedStrike
                || Option == EncounterOption.StanceStrike || Option == EncounterOption.LethalStanceStrike)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterStrikeTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Option, StanceWeapon));
                RemoveFromPanelList(this);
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
            else if (Option == EncounterOption.Reload)
            {
                Encounter.ReloadWeapon(Character);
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
            return new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Option, Capability, StanceWeapon);
        }

        // What the option costs and does, for the bottom of the turn menu.
        public EncounterChoiceCard CreateCard()
        {
            const string LethalText = "Strike to kill with a weapon that usually knocks out instead. The attack takes a circumstance penalty.";
            switch (Option)
            {
                case EncounterOption.LethalStrike:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, OverworldEncounter.GetEncounterStrikeWeapon(Character), LethalText);

                case EncounterOption.EquippedStrike:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, Character.Combat.CurrentWeapon(), "Strike with the weapon in your hands instead of the attack your stance gives.");

                case EncounterOption.LethalEquippedStrike:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, Character.Combat.CurrentWeapon(), LethalText);

                case EncounterOption.StanceStrike:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, StanceWeapon, "Strike with an attack your stance gives.");

                case EncounterOption.LethalStanceStrike:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, StanceWeapon, LethalText);

                case EncounterOption.StrikeSpace:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, OverworldEncounter.GetEncounterStrikeWeapon(Character),
                        "Strike the space where you think a creature you can't detect is. A wrong space, the DC 11 flat check or the roll all read as a miss.");

                case EncounterOption.Stride:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1,
                        "Move up to your Speed of " + PracticeMath.LandSpeedFeet(Character) + " ft. Enemies whose reach you move through may react.");

                case EncounterOption.Fly:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, "Fly up to your fly Speed of " + OverworldEncounter.GetFlySpeedFeet(Character) + " ft.");

                case EncounterOption.RaiseShield:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, "Raise your shield: its bonus adds to your AC until the start of your next turn.");

                case EncounterOption.Reload:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, "Load " + Character.Combat.CurrentWeapon().Name + " so it can be used again.");

                case EncounterOption.DismissStance:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, "Leave your current stance and the attacks it gives.");

                case EncounterOption.CriticalSpecialization:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "When on, your critical hits also apply your weapon's critical specialization effect.");

                case EncounterOption.StrikeFortune:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "When on, a low die roll on the first Strike of your turn is raised.");

                case EncounterOption.EndTurn:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "End your turn. Actions you have not used are lost.");

                case EncounterOption.KeepRegularAction:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "You lost actions: keep a regular action, which any action can use.");

                case EncounterOption.KeepQuickenedAction:
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "You lost actions: keep the quickened action, which only its own uses accept.");

                case EncounterOption.FreeStance:
                    if (Capability == null)
                    {
                        return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, "Enter no stance.");
                    }
                    return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Free, 0, Capability.Description);

                default:
                    return EncounterChoiceCard.CreateStrike(Encounter, Character, OverworldEncounter.GetEncounterStrikeWeapon(Character),
                        "Attack a creature within reach. Clicking an enemy does the same.");
            }
        }

        public override string ToString()
        {
            switch (Option)
            {

                case EncounterOption.FreeStance:
                    if (Capability == null)
                    {
                        return "Decline";
                    }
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

                case EncounterOption.Reload:
                    return "Reload " + Character.Combat.CurrentWeapon().Name;

                case EncounterOption.EndTurn:
                    return "End Turn";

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
                    return new EncounterStrikeVariant(Option, StanceWeapon).GetName(Character);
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
            if (!IsCurrent() || !Encounter.HasDisplacementChoice() || Owner.CancelPressed())
            {
                CloseChoice();
                Owner.EndKeys();
                return;
            }

            if (Encounter.GetCombatPushPrompt() != null)
            {
                if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
                {
                    Encounter.ConfirmCombatPush(Character, RandomHelper.Next(20) + 1);
                    CloseChoice();
                }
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
                        if (!Encounter.IsFollowingDisplacement())
                        {
                            CloseChoice();
                        }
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
            string PushPrompt = Encounter.GetCombatPushPrompt();
            if (PushPrompt != null)
            {
                return PushPrompt;
            }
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
        // The walk a click starts, in the area's local space, planned again when the pointed destination or the combatant moves.
        private readonly List<Vector3> ListPathPoint;
        private bool HasPlannedPath;
        private Vector3 PlannedDestination;
        private Vector3 PlannedStart;
        private float PathUnits;
        private float ReachUnits;

        public ActionPanelOverworldEncounterStride(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability MovementCapability = null, bool UsesGrantedStride = false, EncounterWallRun WallRunRules = null)
            : base("OverworldEncounterStride", Owner, MapManager, Panels, Encounter, Character)
        {
            this.MovementCapability = MovementCapability;
            this.UsesGrantedStride = UsesGrantedStride;
            this.WallRunRules = WallRunRules;
            UsesWallRun = WallRunRules != null;
            ListPathPoint = new List<Vector3>();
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

            HasPlannedPath = HasPlannedPath && HasDestination && !UsesWallRun;
            if (HasDestination && !UsesWallRun)
            {
                ShowStridePath();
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

        // Plans the walk to the pointed destination when it changed, then lays it on the ground: blue as far as the Stride goes, orange past it.
        private void ShowStridePath()
        {
            Vector3 Destination = GetCursorGroundForCharacter();
            if (!HasPlannedPath || Vector3.DistanceSquared(Destination, PlannedDestination) > 1f || Vector3.DistanceSquared(Character.Position, PlannedStart) > 1f)
            {
                ReachUnits = Encounter.PlanStridePreview(Character, Destination, UsesGrantedStride, ListPathPoint);
                PathUnits = 0f;
                for (int P = 1; P < ListPathPoint.Count; P++)
                {
                    PathUnits += Vector3.Distance(ListPathPoint[P - 1], ListPathPoint[P]);
                }

                PlannedDestination = Destination;
                PlannedStart = Character.Position;
                HasPlannedPath = true;
            }

            Vector3 Shift = ChunkOrigin.Shift(CombatFrame.FrameOf(Character));
            List<Vector3> ListReached = new List<Vector3>();
            List<Vector3> ListBeyond = new List<Vector3>();
            float Walked = 0f;
            for (int P = 0; P < ListPathPoint.Count; P++)
            {
                if (P > 0)
                {
                    float Length = Vector3.Distance(ListPathPoint[P - 1], ListPathPoint[P]);
                    if (Walked < ReachUnits && Walked + Length > ReachUnits)
                    {
                        Vector3 StopPoint = ChunkOrigin.ModelWorld(Vector3.Lerp(ListPathPoint[P - 1], ListPathPoint[P], (ReachUnits - Walked) / Length), Shift);
                        ListReached.Add(StopPoint);
                        ListBeyond.Add(StopPoint);
                    }

                    Walked += Length;
                }

                Vector3 PathPoint = ChunkOrigin.ModelWorld(ListPathPoint[P], Shift);
                if (Walked <= ReachUnits + .01f)
                {
                    ListReached.Add(PathPoint);
                }
                else
                {
                    if (ListBeyond.Count == 0 && ListReached.Count > 0)
                    {
                        ListBeyond.Add(ListReached[ListReached.Count - 1]);
                    }

                    ListBeyond.Add(PathPoint);
                }
            }

            MapManager.AddGroundPath(ListReached, 3f, new Color(120, 190, 255, 230));
            MapManager.AddGroundPath(ListBeyond, 3f, new Color(255, 110, 60, 230));
        }

        // Beside the mouse: how far the walk to the pointed destination goes, and where the Stride stops when its Speed runs out first.
        private void DrawPathDistance(CustomSpriteBatch g)
        {
            string DistanceText;
            Color DistanceColor = Color.White;
            if (UsesWallRun)
            {
                float DistanceFeet = Vector3.Distance(Character.Position, CursorGround.From(Owner.Cursor.LocalPosition)) / PracticeMath.ToUnits(1f);
                DistanceText = Math.Round(DistanceFeet) + " ft, Speed " + PracticeMath.LandSpeedFeet(Character) + " ft";
                if (DistanceFeet > PracticeMath.LandSpeedFeet(Character))
                {
                    DistanceColor = Color.OrangeRed;
                }
            }
            else if (!HasPlannedPath)
            {
                return;
            }
            else if (ListPathPoint.Count < 2)
            {
                DistanceText = "No path";
                DistanceColor = Color.OrangeRed;
            }
            else
            {
                DistanceText = Math.Round(PathUnits / PracticeMath.ToUnits(1f)) + " ft";
                if (PathUnits > ReachUnits + 1f)
                {
                    DistanceText += " (Stride stops at " + Math.Round(ReachUnits / PracticeMath.ToUnits(1f)) + " ft)";
                    DistanceColor = Color.OrangeRed;
                }
            }

            EncounterPointer.DrawBesideMouse(g, DistanceText, DistanceColor);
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
