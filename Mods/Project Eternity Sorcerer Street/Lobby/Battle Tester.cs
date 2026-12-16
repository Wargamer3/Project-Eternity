using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using FMOD;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.AnimationScreen;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattle;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BattleTesterScreen : GameScreen
    {
        private enum SetupChoices
        {
            Nothing, DefenderCreature, DefenderItem, DefenderEnchant, DefenderPlayerEnchant, DefenderMapCreatures,
            InvaderCreature, InvaderItem, InvaderEnchant, InvaderPlayerEnchant, InvaderMapCreatures,
        }

        // Where a phase button stops the preparation: right after the named phase has played.
        public enum PreparationStops { TerrainBonuses, DefenderCreatureModifiers, DefenderEnchantModifiers, DefenderItemModifiers, None }

        private enum PhasesChoices { Idle, IntroPhase, Preparation, PrepareAttackPhase, AttackAnimation, BattleResults, ResultPhase }


        private BattleAttackSequence AttackSequence;
        // The attack being played. Null between two attacks.
        private SimulatedBattleAttack ActiveAttack;
        private SimulatedBattlePreparation Preparation;
        private PreparationStops PreparationStop;

        #region Ressources

        private CardSymbols Symbols;

        private BattleContent BattleAssets;
        private SpriteFont fntMenuText;

        private FMODSound sndButtonOver;
        protected FMODSound sndButtonClick;

        #region Setup UI

        private BoxButton DefenderCreatureButton;
        private BoxButton DefenderItemButton;
        private BoxButton DefenderEnchantButton;
        private BoxButton DefenderPlayerEnchantButton;
        private TextInput DefenderPlayerCardsInHandInput;
        private TextInput DefenderPlayerCardsInDeckInput;
        private TextInput DefenderHPInput;
        private TextInput DefenderMaxHPInput;
        private TextInput DefenderSTInput;
        private TextInput DefenderTerrainHPBonusInput;
        private TextInput DefenderSupportSTBonusInput;
        private TextInput DefenderAirLandsInput;
        private TextInput DefenderEarthLandsInput;
        private TextInput DefenderFireLandsInput;
        private TextInput DefenderWaterLandsInput;
        private TextInput DefenderRankInput;
        private TextInput DefenderGoldInput;
        private BoxButton DefenderMapCreaturesButton;
        private TextInput DefenderLapInput;
        private TextInput DefenderRoundInput;
        private BoxDropDownButton DefenderTerrainType;

        private BoxButton InvaderCreatureButton;
        private BoxButton InvaderItemButton;
        private BoxButton InvaderEnchantButton;
        private BoxButton InvaderPlayerEnchantButton;
        private TextInput InvaderPlayerCardsInHandInput;
        private TextInput InvaderPlayerCardsInDeckInput;
        private TextInput InvaderHPInput;
        private TextInput InvaderMaxHPInput;
        private TextInput InvaderSTInput;
        private TextInput InvaderSupportSTBonusInput;
        private TextInput InvaderAirLandsInput;
        private TextInput InvaderEarthLandsInput;
        private TextInput InvaderFireLandsInput;
        private TextInput InvaderWaterLandsInput;
        private TextInput InvaderRankInput;
        private TextInput InvaderGoldInput;
        private TextInput InvaderLapInput;
        private BoxButton InvaderMapCreaturesButton;

        #endregion

        #region Phases UI

        private BoxButton IntroPhaseButton;
        private BoxButton TerrainBonusesButton;
        private BoxButton DefenderCreatureModifiersButton;
        private BoxButton DefenderEnchantModifiersButton;
        private BoxButton DefenderItemModifiersButton;
        private BoxButton BoardBoostsButton;
        private BoxButton AttackPhaseButton;
        private BoxButton CounterPhaseButton;
        private BoxButton ResultPhaseButton;

        #endregion

        private IUIElement[] ArrayMenuButton;

        #endregion

        int ButtonsWidth = 100;
        int HeaderHeight = 30;
        int SetupMenuWidth = 240;
        int SetupMenuItemsDefender = 21;
        int SetupMenuItemsInvader = 18;
        int PhaseMenuItems = 10;
        int PhasesMenuWidth = 150;
        int ButtonHeight;

        private readonly Player ActivePlayer;
        private readonly bool UseGlobalBook;
        private CardBook ActiveBook;
        private static CardBook AllCardsBook;

        private int CursorIndex;
        private SetupChoices SetupChoice;
        private PhasesChoices PhasesChoice;
        private PhasesChoices PhasesEnd;
        private SimulatedBattleResult ResultSequence;
        private EditBookCardListFilterScreen CardSelectionScreen;
        private SorcererStreetBattleContext Context;
        private double BattleIntroTime;
        private SorcererStreetBattleParams Params;

        private BattleCreatureInfo InvaderCreature;
        private BattleCreatureInfo DefenderCreature;

        private List<SimpleAnimation> ListAttackAnimation;
        private readonly Dictionary<BattleCreatureInfo, PreviousAttackAnimation> DicPreviousAttackAnimation;

        private Dictionary<CreatureCard.ElementalAffinity, byte> DicCreatureCountByElementType;
        private CardBook ActiveBookSelection
        {
            get
            {
                if (UseGlobalBook)
                {
                    return AllCardsBook;
                }
                return ActiveBook;
            }
        }

        private sealed class PreviousAttackAnimation
        {
            public readonly SimpleAnimation Animation;
            public readonly Vector2 Position;

            public PreviousAttackAnimation(SimpleAnimation Animation, Vector2 Position)
            {
                this.Animation = Animation;
                this.Position = Position;
            }
        }

        public BattleTesterScreen(CardSymbols Symbols, Player ActivePlayer, bool UseGlobalBook)
        {
            DicPreviousAttackAnimation = new Dictionary<BattleCreatureInfo, PreviousAttackAnimation>();
            this.ActivePlayer = ActivePlayer;
            this.Symbols = Symbols;
            this.UseGlobalBook = UseGlobalBook;

            ActiveBook = ActivePlayer.Inventory.ActiveBook;
            AllCardsBook = CardBook.LoadGlobalBook();

            ListAttackAnimation = new List<SimpleAnimation>();
            DicCreatureCountByElementType = new Dictionary<CreatureCard.ElementalAffinity, byte>();
            DicCreatureCountByElementType.Add(CreatureCard.ElementalAffinity.Air, 2);
            DicCreatureCountByElementType.Add(CreatureCard.ElementalAffinity.Earth, 2);
            DicCreatureCountByElementType.Add(CreatureCard.ElementalAffinity.Fire, 2);
            DicCreatureCountByElementType.Add(CreatureCard.ElementalAffinity.Water, 2);
            DicCreatureCountByElementType.Add(CreatureCard.ElementalAffinity.Neutral, 2);
        }

        public override void Load()
        {
            BattleAssets = new BattleContent(Content);
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            Params = new SorcererStreetBattleParams(new SorcererStreetBattleContext());
            Context = Params.GlobalContext;
            Params.ActiveParser = new BattleTesterFormulaParser(Params);
            Context.ListSummonedCreature = new List<TerrainSorcererStreet>();
            Context.DicCreatureCountByElementType = DicCreatureCountByElementType;
            Context.SetBattleTerritory(new TerrainSorcererStreet(0, 0, 0, 0, 0, 0, 0));
            Context.BattleTerritory.LandLevel = 1;
            Context.BattleTerritory.TerrainTypeIndex = 2;
            Context.EffectActivationPhase = SorcererStreetBattleContext.EffectActivationPhases.Battle;
            InvaderCreature = Context.SelfCreature;
            DefenderCreature = Context.OpponentCreature;
            ButtonHeight = fntMenuText.LineSpacing + 2;
            sndButtonOver = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Over.wav");
            sndButtonClick = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Click.wav");
            int MenuHeight = ButtonHeight * SetupMenuItemsInvader;
            int X = SetupMenuWidth;
            int Y = (Constants.Height - MenuHeight - HeaderHeight) / 2 + HeaderHeight;
        #region Setup UI
            InvaderCreatureButton = new BoxButton(new Rectangle(X, Y, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, InvaderCreatureSelection);
            InvaderItemButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, InvaderItemSelection);
            InvaderEnchantButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, InvaderEnchantSelection);
            InvaderPlayerEnchantButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, InvaderPlayerEnchantSelection);
            InvaderPlayerCardsInHandInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderPlayerCardsInHand, true);
            InvaderPlayerCardsInHandInput.SetText("1");
            InvaderPlayerCardsInDeckInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderPlayerCardsInDeck, true);
            InvaderPlayerCardsInDeckInput.SetText("1");
            InvaderHPInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderHPInput, true);
            InvaderHPInput.SetText("30");
            InvaderMaxHPInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderMaxHPInput, true);
            InvaderMaxHPInput.SetText("30");
            InvaderSTInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderSTInput, true);
            InvaderSTInput.SetText("30");
            InvaderSupportSTBonusInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderSupportSTBonusInput, true);
            InvaderSupportSTBonusInput.SetText("1");
            InvaderAirLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderAirLandsInput, true);
            InvaderAirLandsInput.SetText("1");
            InvaderEarthLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderEarthLandsInput, true);
            InvaderEarthLandsInput.SetText("1");
            InvaderFireLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderFireLandsInput, true);
            InvaderFireLandsInput.SetText("1");
            InvaderWaterLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderWaterLandsInput, true);
            InvaderWaterLandsInput.SetText("1");
            InvaderRankInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderRankInput, true);
            InvaderRankInput.SetText("1");
            InvaderGoldInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderGoldInput, true);
            InvaderGoldInput.SetText("100");
            InvaderLapInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetInvaderLapInput, true);
            InvaderLapInput.SetText("0");
            InvaderMapCreaturesButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, InvaderMapCreaturesSelection);
            MenuHeight = ButtonHeight * SetupMenuItemsDefender;
            X = Constants.Width - ButtonsWidth;
            Y = (Constants.Height - MenuHeight - HeaderHeight) / 2 + HeaderHeight;
            DefenderCreatureButton = new BoxButton(new Rectangle(X, Y, ButtonsWidth, fntMenuText.LineSpacing), fntMenuText, "Select", OnButtonOver, DefenderCreatureSelection);
            DefenderItemButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, DefenderItemSelection);
            DefenderEnchantButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, DefenderEnchantSelection);
            DefenderPlayerEnchantButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, DefenderPlayerEnchantSelection);
            DefenderPlayerCardsInHandInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderPlayerCardsInHand, true);
            DefenderPlayerCardsInHandInput.SetText("1");
            DefenderPlayerCardsInDeckInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderPlayerCardsInDeck, true);
            DefenderPlayerCardsInDeckInput.SetText("1");
            DefenderHPInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderHPInput, true);
            DefenderHPInput.SetText("30");
            DefenderMaxHPInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderMaxHPInput, true);
            DefenderMaxHPInput.SetText("30");
            DefenderSTInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderSTInput, true);
            DefenderSTInput.SetText("30");
            DefenderTerrainHPBonusInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderTerrainHPBonusInput, true);
            DefenderTerrainHPBonusInput.SetText("1");
            DefenderSupportSTBonusInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderSupportSTBonusInput, true);
            DefenderSupportSTBonusInput.SetText("1");
            DefenderAirLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderAirLandsInput, true);
            DefenderAirLandsInput.SetText("1");
            DefenderEarthLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderEarthLandsInput, true);
            DefenderEarthLandsInput.SetText("1");
            DefenderFireLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderFireLandsInput, true);
            DefenderFireLandsInput.SetText("1");
            DefenderWaterLandsInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderWaterLandsInput, true);
            DefenderWaterLandsInput.SetText("1");
            DefenderRankInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderRankInput, true);
            DefenderRankInput.SetText("2");
            DefenderGoldInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderGoldInput, true);
            DefenderGoldInput.SetText("100");
            DefenderMapCreaturesButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, ButtonsWidth, ButtonHeight), fntMenuText, "Select", OnButtonOver, DefenderMapCreaturesSelection);
            DefenderLapInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetDefenderLapInput, true);
            DefenderLapInput.SetText("0");
            DefenderRoundInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(X + 10, Y += ButtonHeight), new Vector2(ButtonsWidth, ButtonHeight), SetRoundInput, true);
            DefenderRoundInput.SetText("1");
            DefenderTerrainType = new BoxDropDownButton(new Rectangle(X, Y += ButtonHeight, 95, 30), fntMenuText, TerrainSorcererStreet.FireElement, new string[] { TerrainSorcererStreet.FireElement, TerrainSorcererStreet.WaterElement, TerrainSorcererStreet.EarthElement,
                TerrainSorcererStreet.AirElement, TerrainSorcererStreet.NeutralElement }, OnButtonOver, (SelectedItem) =>
            {
                SetDefenderTerrainTerrainTypeIndex(SelectedItem);
            });
        #endregion
        #region Phases UI
            MenuHeight = ButtonHeight * PhaseMenuItems;
            X = (Constants.Width - PhasesMenuWidth) / 2;
            Y = (Constants.Height - MenuHeight - HeaderHeight) / 2 + HeaderHeight;
            IntroPhaseButton = new BoxButton(new Rectangle(X, Y, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Intro Modifier", OnButtonOver, IntroPhaseSelection);
            TerrainBonusesButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Terrain Bonuses", OnButtonOver, TerrainBonusesSelection);
            DefenderCreatureModifiersButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Defender Creature", OnButtonOver, DefenderCreatureModifiersSelection);
            DefenderEnchantModifiersButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Defender Enchant", OnButtonOver, DefenderEnchantModifiersSelection);
            DefenderItemModifiersButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Defender Item", OnButtonOver, DefenderItemModifiersSelection);
            BoardBoostsButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Board Boosts", OnButtonOver, BoardBoostsSelection);
            AttackPhaseButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Attack", OnButtonOver, AttackPhaseSelection);
            CounterPhaseButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Counter", OnButtonOver, CounterPhaseSelection);
            ResultPhaseButton = new BoxButton(new Rectangle(X, Y += ButtonHeight, PhasesMenuWidth, fntMenuText.LineSpacing), fntMenuText, "Result", OnButtonOver, ResultPhaseSelection);
        #endregion
            ArrayMenuButton = new IUIElement[]
            {
                DefenderCreatureButton,
                DefenderItemButton,
                DefenderEnchantButton,
                DefenderPlayerEnchantButton,
                DefenderPlayerCardsInHandInput,
                DefenderPlayerCardsInDeckInput,
                DefenderHPInput,
                DefenderMaxHPInput,
                DefenderSTInput,
                DefenderTerrainHPBonusInput,
                DefenderSupportSTBonusInput,
                DefenderAirLandsInput,
                DefenderEarthLandsInput,
                DefenderFireLandsInput,
                DefenderWaterLandsInput,
                DefenderRankInput,
                DefenderGoldInput,
                DefenderMapCreaturesButton,
                DefenderLapInput,
                DefenderRoundInput,
                DefenderTerrainType,
                InvaderCreatureButton,
                InvaderItemButton,
                InvaderEnchantButton,
                InvaderPlayerEnchantButton,
                InvaderPlayerCardsInHandInput,
                InvaderPlayerCardsInDeckInput,
                InvaderHPInput,
                InvaderMaxHPInput,
                InvaderSTInput,
                InvaderSupportSTBonusInput,
                InvaderAirLandsInput,
                InvaderEarthLandsInput,
                InvaderFireLandsInput,
                InvaderWaterLandsInput,
                InvaderRankInput,
                InvaderGoldInput,
                InvaderLapInput,
                InvaderMapCreaturesButton,
                IntroPhaseButton,
                TerrainBonusesButton,
                DefenderCreatureModifiersButton,
                DefenderEnchantModifiersButton,
                DefenderItemModifiersButton,
                BoardBoostsButton,
                AttackPhaseButton,
                CounterPhaseButton,
                ResultPhaseButton,
            };
            AllCardsBook = CardBook.LoadGlobalBook();
            Card CopyCard = ActiveBook.DicCardsByType[CreatureCard.CreatureCardType].First().Value.Card;
            Context.OpponentCreature.Owner = new Player("Defender Player", "Defender Player", false);
            Context.OpponentCreature.OwnerTeam = new Team(2);
            Context.OpponentCreature.OwnerTeam.Rank = 2;
            Context.OpponentCreature.Owner.Gold = 100;
            Context.OpponentCreature.Owner.ListCardInHand.Add(new CreatureCard(""));
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Air, 1);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Earth, 1);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Fire, 1);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Water, 1);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Neutral, 1);
            Context.OpponentCreature.Creature = (CreatureCard)CopyCard.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            Context.OpponentCreature.Animation = new SimpleAnimation("Defender", "Defender", Context.OpponentCreature.Creature.sprCard);
            Context.OpponentCreature.Animation.Position = new Vector2(Constants.Width - Context.OpponentCreature.Creature.sprCard.Width - Constants.Width / 9, Constants.Height / 12);
            Context.OpponentCreature.Animation.Scale = new Vector2(1f);
            DefenderHPInput.SetText(Context.OpponentCreature.Creature.OriginalMaxHP.ToString());
            DefenderMaxHPInput.SetText(Context.OpponentCreature.Creature.OriginalMaxHP.ToString());
            DefenderSTInput.SetText(Context.OpponentCreature.Creature.OriginalST.ToString());
            Context.SelfCreature.Owner = new Player("Invader Player", "Invader Player", false);
            Context.SelfCreature.OwnerTeam = new Team(1);
            Context.SelfCreature.OwnerTeam.Rank = 1;
            Context.SelfCreature.Owner.Gold = 100;
            Context.SelfCreature.Owner.ListCardInHand.Add(new CreatureCard(""));
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Air, 1);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Earth, 1);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Fire, 1);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Water, 1);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType.Add((byte)CreatureCard.ElementalAffinity.Neutral, 1);
            Context.SelfCreature.Creature = (CreatureCard)CopyCard.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            Context.SelfCreature.Animation = new SimpleAnimation("Invader", "Invader", Context.SelfCreature.Creature.sprCard);
            Context.SelfCreature.Animation.Position = new Vector2(Constants.Width / 9, Constants.Height / 12);
            Context.SelfCreature.Animation.Scale = new Vector2(1f);
            InvaderHPInput.SetText(Context.OpponentCreature.Creature.OriginalMaxHP.ToString());
            InvaderMaxHPInput.SetText(Context.OpponentCreature.Creature.OriginalMaxHP.ToString());
            InvaderSTInput.SetText(Context.OpponentCreature.Creature.OriginalST.ToString());
            Context.TerrainHolder = new SorcererStreetTerrainHolder();
            Context.TerrainHolder.LoadData();
            if (Context.ListActivatedEffect.Count > 0)
            {
                Context.ListActivatedEffect.Clear();
            }

            InitializeRecyclingBook(Context.SelfCreature.Owner);
            InitializeRecyclingBook(Context.OpponentCreature.Owner);
            Context.SetBeforeBattle(InvaderCreature, DefenderCreature);
        }

        private void InitializeRecyclingBook(Player SimulationOwner)
        {
            // Copy the selected book into private tester state; never change the player's book.
            SimulationOwner.ListCardInDeck.Clear();
            SimulationOwner.ListRemainingCardInDeck.Clear();
            foreach (CardInfo BookCardInfo in ActiveBook.ListCard)
            {
                for (int Q = 0; Q < BookCardInfo.QuantityOwned; Q++)
                {
                    Card Template = BookCardInfo.Card.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                    SimulationOwner.ListCardInDeck.Add(Template);
                    SimulationOwner.ListRemainingCardInDeck.Add(Template.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
                }
            }

            // The virtual equipped card represents a card already drawn from this private book.
            if (SimulationOwner.ListRemainingCardInDeck.Count > 0)
            {
                SimulationOwner.ListRemainingCardInDeck.RemoveAt(0);
            }
        }

        public override void Update(GameTime gameTime)
        {
            Context.AbilityPlayback.UpdateCompletingAbilitySounds();
            Context.DrawMessage.Update();
            GetMenuResponse();
            if (InputHelper.InputConfirmPressed())
            {
            }
            else if (InputHelper.InputCancelPressed())
            {
            }
            else if (InputHelper.InputUpPressed())
            {
                if (--CursorIndex < 0)
                {
                    CursorIndex = ActivePlayer.Inventory.DicOwnedBook.Count + 1;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                if (++CursorIndex > ActivePlayer.Inventory.DicOwnedBook.Count + 1)
                {
                    CursorIndex = 0;
                }
            }

            foreach (IUIElement ActiveButton in ArrayMenuButton)
            {
                ActiveButton.Update(gameTime);
            }

            if (!ActionPanelBattle.HasFinishedUpdatingBars(gameTime, Context) && ListAttackAnimation.Count == 0)
            {
                return;
            }

            switch (PhasesChoice)
            {
                case PhasesChoices.Idle:
                    ActionPanelBattle.UpdateCards(gameTime, Context);
                    break;

                case PhasesChoices.IntroPhase:
                    if (!UpdateBattleIntro(gameTime))
                    {
                        PhasesChoice = PhasesChoices.Idle;
                    }

                    if (!Context.SelfCreature.Creature.UseCardAnimation && Context.SelfCreature.Animation.HasEnded)
                    {
                        BattleCardAnimation UnusedIdleAnimation = new BattleCardAnimation(Context.SelfCreature.Creature.IdleAnimationPath, Context.SelfCreature, true, true, false, null);
                        UnusedIdleAnimation.LoadOnBattleCard();
                        Context.SelfCreature.Animation.Position = new Vector2(1750, 190);
                    }

                    break;

                case PhasesChoices.Preparation:
                    if (Context.DrawMessage.HoldsBattleEntry)
                    {
                        break;
                    }

                    if (Context.AbilitySequence.Update(gameTime, Content))
                    {
                        break;
                    }

                    if (HasReachedPreparationStop() || Preparation.IsComplete)
                    {
                        if (PhasesEnd == PhasesChoices.Preparation)
                        {
                            PhasesChoice = PhasesChoices.Idle;
                            break;
                        }

                        Context.ListActivatedEffect.Clear();
                        if (!Context.SelfCreature.Creature.UseCardAnimation)
                        {
                            BattleCardAnimation UnusedIdleAnimation = new BattleCardAnimation(Context.SelfCreature.Creature.IdleAnimationPath, Context.SelfCreature, true, true, false, null);
                            UnusedIdleAnimation.LoadOnBattleCard();
                            Context.SelfCreature.Animation.Position = new Vector2(1750, 190);
                        }

                        PhasesChoice = PhasesChoices.PrepareAttackPhase;
                        break;
                    }

                    Preparation.StartNextPhase();
                    break;

                case PhasesChoices.PrepareAttackPhase:
                    if (!Context.AbilitySequence.Update(gameTime, Content))
                    {
                        AttackSequence = new BattleAttackSequence(Context);
                        ActiveAttack = null;
                        StartNextAttackPhase();
                    }

                    break;

                case PhasesChoices.AttackAnimation:
                    if (UpdateAttackAnimation(gameTime))
                    {
                        StartNextAttackPhase();
                    }

                    break;

                case PhasesChoices.BattleResults:
                    if (Context.AbilitySequence.Update(gameTime, Content))
                    {
                        break;
                    }

                    // The last step's animations play before the battle ends.
                    if (!ResultSequence.IsComplete)
                    {
                        ResultSequence.AdvanceBattleSequence();
                        if (ResultSequence.VictoryCompletedThisStep && ResultSequence.HasWinner)
                        {
                            Context.TotalCreaturesDestroyed++;
                        }

                        break;
                    }

                    BattleCreatureRelocation.ReturnDisplacedCreatureToHand(Context, Context.InvaderCreature, Params);
                    BattleCreatureRelocation.ReturnDisplacedCreatureToHand(Context, Context.DefenderCreature, Params);
                    PhasesChoice = PhasesChoices.Idle;
                    Context.InvaderCreature.HideBattleCard = false;
                    Context.DefenderCreature.HideBattleCard = false;
                    Context.SelfCreature.Animation = new SimpleAnimation("Invader", "Invader", Context.SelfCreature.Creature.sprCard);
                    Context.SelfCreature.Animation.Position = new Vector2(Constants.Width / 9, Constants.Height / 12);
                    Context.SelfCreature.Animation.Scale = new Vector2(1f);
                    Context.OpponentCreature.Animation = new SimpleAnimation("Defender", "Defender", Context.OpponentCreature.Creature.sprCard);
                    Context.OpponentCreature.Animation.Position = new Vector2(Constants.Width - Context.OpponentCreature.Creature.sprCard.Width - Constants.Width / 9, Constants.Height / 12);
                    Context.OpponentCreature.Animation.Scale = new Vector2(1f);
                    DefenderSTInput.SetText(Context.OpponentCreature.Creature.CurrentST.ToString());
                    DefenderMaxHPInput.SetText(Context.OpponentCreature.Creature.MaxHP.ToString());
                    DefenderGoldInput.SetText(Context.OpponentCreature.Owner.Gold.ToString());
                    InvaderSTInput.SetText(Context.SelfCreature.Creature.CurrentST.ToString());
                    InvaderMaxHPInput.SetText(Context.SelfCreature.Creature.MaxHP.ToString());
                    InvaderGoldInput.SetText(Context.SelfCreature.Owner.Gold.ToString());
                    DefenderTerrainHPBonusInput.SetText((Context.BattleTerritory.LandLevel).ToString());
                    break;

                default:
                    break;
            }
        }

        private void GetMenuResponse()
        {
            if (CardSelectionScreen == null || CardSelectionScreen.ListSelectedCard == null)
            {
                return;
            }

            SpellCard ActiveSpellCard;

            switch (SetupChoice)
            {
                case SetupChoices.DefenderCreature:
                    Context.OpponentCreature.Creature = (CreatureCard)CardSelectionScreen.ListSelectedCard[0];
                    Context.OpponentCreature.Animation = new SimpleAnimation("Defender", "Defender", Context.OpponentCreature.Creature.sprCard);
                    Context.OpponentCreature.Animation.Position = new Vector2(Constants.Width - Context.OpponentCreature.Creature.sprCard.Width - Constants.Width / 9, Constants.Height / 12);
                    Context.OpponentCreature.Animation.Scale = new Vector2(1f);
                    DefenderHPInput.SetText(Context.OpponentCreature.Creature.OriginalMaxHP.ToString());
                    DefenderMaxHPInput.SetText(Context.OpponentCreature.Creature.OriginalMaxHP.ToString());
                    DefenderSTInput.SetText(Context.OpponentCreature.Creature.OriginalST.ToString());
                    break;

                case SetupChoices.InvaderCreature:
                    Context.SelfCreature.Creature = (CreatureCard)CardSelectionScreen.ListSelectedCard[0];
                    Context.SelfCreature.Animation = new SimpleAnimation("Invader", "Invader", Context.SelfCreature.Creature.sprCard);
                    Context.SelfCreature.Animation.Position = new Vector2(Constants.Width / 9, Constants.Height / 12);
                    Context.SelfCreature.Animation.Scale = new Vector2(1f);
                    InvaderHPInput.SetText(Context.SelfCreature.Creature.OriginalMaxHP.ToString());
                    InvaderMaxHPInput.SetText(Context.SelfCreature.Creature.OriginalMaxHP.ToString());
                    InvaderSTInput.SetText(Context.SelfCreature.Creature.OriginalST.ToString());
                    break;

                case SetupChoices.DefenderItem:
                    Context.OpponentCreature.Item = CardSelectionScreen.ListSelectedCard[0].Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                    break;

                case SetupChoices.InvaderItem:
                    Context.SelfCreature.Item = CardSelectionScreen.ListSelectedCard[0].Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                    break;

                case SetupChoices.DefenderEnchant:
                    ActiveSpellCard = (SpellCard)CardSelectionScreen.ListSelectedCard[0];
                    if (ActiveSpellCard.TargetsAllPlayers())
                    {
                        ActiveSpellCard.GetAvailableActivation(null);
                    }
                    break;

                case SetupChoices.InvaderPlayerEnchant:
                    ActiveSpellCard = (SpellCard)CardSelectionScreen.ListSelectedCard[0];
                    if (ActiveSpellCard.TargetsAllPlayers())
                    {
                        PushScreen(new PlayerEnchantSelectionScreen(Context, Context.SelfCreature, Context.OpponentCreature, ActiveSpellCard.ListSpell[0]));
                    }
                    break;

                case SetupChoices.DefenderPlayerEnchant:
                    ActiveSpellCard = (SpellCard)CardSelectionScreen.ListSelectedCard[0];
                    if (ActiveSpellCard.TargetsAllPlayers())
                    {
                        PushScreen(new PlayerEnchantSelectionScreen(Context, Context.OpponentCreature, Context.SelfCreature, ActiveSpellCard.ListSpell[0]));
                    }
                    break;
            }
            SetupChoice = SetupChoices.Nothing;
            CardSelectionScreen = null;
        }

        private void OnButtonOver()
        {
            sndButtonOver.Play();
        }

        private void StartBattleResults()
        {
            ResultSequence = new SimulatedBattleResult(Context, Params.Map);
            PhasesChoice = PhasesChoices.BattleResults;
        }

        // Plays the next step of the attack under way, or of the following attack once it is over.
        private void StartNextAttackPhase()
        {
            if (ActiveAttack == null || ActiveAttack.IsComplete)
            {
                ActiveAttack = AttackSequence.GetNextAttack();
            }

            if (ActiveAttack == null)
            {
                StartBattleResults();
                return;
            }

            ActiveAttack.StartNextPhase();
            if (ActiveAttack.HitLandedThisStep)
            {
                StartAttackAnimation(ActiveAttack);
            }
            else if (ActiveAttack.DamageAppliedThisStep)
            {
                StartDamageAnimation(ActiveAttack);
            }

            PhasesChoice = PhasesChoices.AttackAnimation;
        }

        private void StartAttackAnimation(SimulatedBattleAttack StartedAttack)
        {
            BattleCreatureInfo FirstAttacker = StartedAttack.Attacker;
            BattleCreatureInfo Defender = StartedAttack.Defender;

            int Damage = Defender.DamageReceived;
            DicPreviousAttackAnimation[FirstAttacker] = new PreviousAttackAnimation(FirstAttacker.Animation, FirstAttacker.Animation.Position);
            DicPreviousAttackAnimation[Defender] = new PreviousAttackAnimation(Defender.Animation, Defender.Animation.Position);
            if (FirstAttacker.Creature.UseCardAnimation)
            {
                foreach (BattleAttackAnimation AttackAnimationToPlay in BattleAttackAnimation.GetAttackAnimations(FirstAttacker, Defender, Context))
                {
                    bool TargetDefends = AttackAnimationToPlay.TargetCreature == Context.DefenderCreature;
                    ListAttackAnimation.Add(LoadCardAttackAnimation(TargetDefends, AttackAnimationToPlay.AnimationPath, AttackAnimationToPlay.TargetCreature, AttackAnimationToPlay.DeathAnimationPath));
                }
            }
            else
            {
                if (FirstAttacker.DamageWasCritical)
                {
                    ListAttackAnimation.Add(LoadAttackAnimation(FirstAttacker == Context.DefenderCreature, BattleAttackResultAnimation.CriticalHitAnimationPath, FirstAttacker));
                }

                if (FirstAttacker.DamageWasPenetrating)
                {
                    ListAttackAnimation.Add(LoadAttackAnimation(Defender == Context.DefenderCreature, BattleAttackResultAnimation.GetPenetrationAnimationPath(Defender, Context), Defender));
                }

                if (FirstAttacker.DamageNeutralizedByOpponent > 0)
                {
                    ListAttackAnimation.Add(LoadAttackAnimation(Defender == Context.DefenderCreature, BattleAttackResultAnimation.DefenseAnimationPath, Defender));
                }

                if (Damage > 0)
                {
                    ListAttackAnimation.Add(LoadAttackAnimation(Defender == Context.OpponentCreature, FirstAttacker.Creature.AttackStartAnimationPath, FirstAttacker));
                    FirstAttacker.Animation.Position = new Vector2(1750, 190);
                    string DeathAnimationPath = FirstAttacker.Creature.InvaderDeathAnimationPath;
                    if (Defender == Context.DefenderCreature)
                    {
                        DeathAnimationPath = FirstAttacker.Creature.DefenderDeathAnimationPath;
                    }
                    ListAttackAnimation.Add(LoadCardAttackAnimation(Defender == Context.OpponentCreature, FirstAttacker.Creature.AttackEndAnimationPath, Defender, DeathAnimationPath));
                    Defender.Animation.Position = new Vector2(573, 90);
                    FirstAttacker.Animation = null;
                    Defender.Animation = null;
                    Defender.Animation = new SimpleAnimation("Defender", "Defender", Context.OpponentCreature.Creature.sprCard);
                    Defender.Animation.Position = new Vector2(Constants.Width - Context.OpponentCreature.Creature.sprCard.Width - Constants.Width / 9, Constants.Height / 12);
                    Defender.Animation.Scale = new Vector2(1f);
                }
                else if (FirstAttacker.DamageNeutralizedByOpponent == 0)
                {
                    ListAttackAnimation.Add(LoadAttackAnimation(Defender == Context.DefenderCreature, "Sorcerer Street/Default", Defender));
                }
            }

            ShowAttackAnimation(ListAttackAnimation[0]);
        }

        // Once the damage is taken: the reflection and the reflected hit, then the attacker's confusion.
        private void StartDamageAnimation(SimulatedBattleAttack StartedAttack)
        {
            BattleCreatureInfo FirstAttacker = StartedAttack.Attacker;
            BattleCreatureInfo Defender = StartedAttack.Defender;

            BattleAttackAnimation.MarkDefenderDeath(FirstAttacker, Defender, Context);
            foreach (BattleAttackAnimation DamageAnimationToPlay in BattleAttackAnimation.GetDamageAnimations(FirstAttacker, Defender, Context))
            {
                if (!DicPreviousAttackAnimation.ContainsKey(DamageAnimationToPlay.TargetCreature))
                {
                    DicPreviousAttackAnimation.Add(DamageAnimationToPlay.TargetCreature, new PreviousAttackAnimation(DamageAnimationToPlay.TargetCreature.Animation, DamageAnimationToPlay.TargetCreature.Animation.Position));
                }

                bool TargetDefends = DamageAnimationToPlay.TargetCreature == Context.DefenderCreature;
                ListAttackAnimation.Add(LoadCardAttackAnimation(TargetDefends, DamageAnimationToPlay.AnimationPath, DamageAnimationToPlay.TargetCreature, DamageAnimationToPlay.DeathAnimationPath));
            }

            if (ListAttackAnimation.Count > 0)
            {
                ShowAttackAnimation(ListAttackAnimation[0]);
            }
        }

        private BattleCardAnimation LoadAttackAnimation(bool AnimationOnRight, string AnimationPath, BattleCreatureInfo AnimatedCreature)
        {
            BattleCardAnimation AttackAnimation = new BattleCardAnimation(AnimationPath, AnimatedCreature, AnimationOnRight, false, false, Content);
            AttackAnimation.LoadOnBattleCard();
            return AttackAnimation;
        }

        private BattleCardAnimation LoadCardAttackAnimation(bool AnimationOnRight, string AnimationPath, BattleCreatureInfo AnimatedCreature, string DeathAnimationPath)
        {
            BattleCardAnimation AttackAnimation = LoadAttackAnimation(AnimationOnRight, AnimationPath, AnimatedCreature);
            if (AnimatedCreature.FinalHP <= 0 && DeathAnimationPath != null)
            {
                AnimatedCreature.PendingCardDeathAnimationPath = DeathAnimationPath;
            }

            return AttackAnimation;
        }

        private static void ShowAttackAnimation(SimpleAnimation AttackAnimation)
        {
            BattleCreatureInfo AnimatedCreature = ((AnimationScreen)AttackAnimation.ActiveAnimation).AnimatedCreature;
            if (AnimatedCreature.Creature.UseCardAnimation)
            {
                AnimatedCreature.EffectAnimation = AttackAnimation;
            }
            else
            {
                AnimatedCreature.Animation = AttackAnimation;
            }
        }

        private void RestoreAttackCards()
        {
            foreach (KeyValuePair<BattleCreatureInfo, PreviousAttackAnimation> PreviousAttack in DicPreviousAttackAnimation)
            {
                PreviousAttack.Key.Animation = PreviousAttack.Value.Animation;
                PreviousAttack.Key.EffectAnimation = null;
                PreviousAttack.Value.Animation.Position = PreviousAttack.Value.Position;
            }
        }

        private bool UpdateAttackAnimation(GameTime gameTime)
        {
            if (ListAttackAnimation.Count == 0)
            {
                return !Context.AbilitySequence.Update(gameTime, Content);
            }

            ActionPanelBattle.UpdateCards(gameTime, Context);
            if (!ListAttackAnimation[0].HasEnded)
            {
                return false;
            }

            ListAttackAnimation[0].ActiveAnimation.Unload();
            RestoreAttackCards();
            ListAttackAnimation.RemoveAt(0);
            if (ListAttackAnimation.Count > 0)
            {
                ShowAttackAnimation(ListAttackAnimation[0]);
                return false;
            }

            DicPreviousAttackAnimation.Clear();
            return !Context.AbilitySequence.Update(gameTime, Content);
        }

        public override void Unload()
        {
            if (Context != null)
            {
                Context.AbilityPlayback.ClearAnimations();
            }
            foreach (SimpleAnimation AttackAnimation in ListAttackAnimation)
            {
                AttackAnimation.ActiveAnimation.Unload();
            }

            ListAttackAnimation.Clear();
            RestoreAttackCards();
            DicPreviousAttackAnimation.Clear();
            base.Unload();
        }

        #region Setup UI

        private void DefenderCreatureSelection()
        {
            SetupChoice = SetupChoices.DefenderCreature;
            PhasesChoice = PhasesChoices.Idle;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.Creatures, Context.OpponentCreature.Creature, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void DefenderItemSelection()
        {
            SetupChoice = SetupChoices.DefenderItem;
            PhasesChoice = PhasesChoices.Idle;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.Item, Context.OpponentCreature.Item, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void DefenderEnchantSelection()
        {
            SetupChoice = SetupChoices.DefenderEnchant;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.EnchantCreature, null, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void DefenderPlayerEnchantSelection()
        {
            SetupChoice = SetupChoices.DefenderPlayerEnchant;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.EnchantPlayer, null, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void DefenderMapCreaturesSelection()
        {
            SetupChoice = SetupChoices.DefenderMapCreatures;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.Creatures, null, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void SetDefenderPlayerCardsInHand(TextInput Sender, string InputValue)
        {
            int CardsInHand;
            int.TryParse(InputValue, out CardsInHand);
            while (Context.OpponentCreature.Owner.ListCardInHand.Count < CardsInHand)
            {
                Context.OpponentCreature.Owner.ListCardInHand.Add(new CreatureCard("Dummy"));
            }
            while (Context.OpponentCreature.Owner.ListCardInHand.Count > CardsInHand)
            {
                Context.OpponentCreature.Owner.ListCardInHand.RemoveAt(0);
            }
        }

        private void SetDefenderPlayerCardsInDeck(TextInput Sender, string InputValue)
        {
            int CardsInHand;
            int.TryParse(InputValue, out CardsInHand);
            while (Context.OpponentCreature.Owner.ListCardInDeck.Count < CardsInHand)
            {
                Context.OpponentCreature.Owner.ListCardInDeck.Add(new CreatureCard("Dummy"));
            }
            while (Context.OpponentCreature.Owner.ListCardInDeck.Count > CardsInHand)
            {
                Context.OpponentCreature.Owner.ListCardInDeck.RemoveAt(0);
            }
        }

        private void SetDefenderHPInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.OpponentCreature.Creature.CurrentHP);
        }

        private void SetDefenderMaxHPInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.OpponentCreature.Creature.MaxHP);
        }

        private void SetDefenderSTInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.OpponentCreature.Creature.CurrentST);
        }

        private void SetDefenderTerrainHPBonusInput(TextInput Sender, string InputValue)
        {
            int.TryParse(DefenderTerrainHPBonusInput.Text, out Context.BattleTerritory.LandLevel);
        }

        private void SetDefenderSupportSTBonusInput(TextInput Sender, string InputValue)
        {
        }

        private void SetDefenderAirLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Air] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Air] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Air] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Air]);
        }

        private void SetDefenderEarthLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Earth] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Earth] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Earth] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(
                byte)CreatureCard.ElementalAffinity.Earth]);
        }

        private void SetDefenderFireLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Fire] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Fire] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Fire] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(
                byte)CreatureCard.ElementalAffinity.Fire]);
        }

        private void SetDefenderWaterLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Water] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Water] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Water] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(
                byte)CreatureCard.ElementalAffinity.Water]);
        }

        private void SetDefenderRankInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.OpponentCreature.OwnerTeam.Rank);
        }

        private void SetDefenderGoldInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.OpponentCreature.Owner.Gold);
        }

        private void SetDefenderLapInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.OpponentCreature.Owner.CompletedLaps);
        }

        private void SetRoundInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.CurrentTurn);
        }

        private void SetDefenderTerrainTerrainTypeIndex(string SelectedItem)
        {
            switch (SelectedItem)
            {
                case TerrainSorcererStreet.FireElement:
                    Context.BattleTerritory.TerrainTypeIndex = 2;
                    break;

                case TerrainSorcererStreet.WaterElement:
                    Context.BattleTerritory.TerrainTypeIndex = 3;
                    break;

                case TerrainSorcererStreet.EarthElement:
                    Context.BattleTerritory.TerrainTypeIndex = 4;
                    break;

                case TerrainSorcererStreet.AirElement:
                    Context.BattleTerritory.TerrainTypeIndex = 5;
                    break;

                case TerrainSorcererStreet.NeutralElement:
                    Context.BattleTerritory.TerrainTypeIndex = 6;
                    break;
            }
        }

        #region Invader

        private void InvaderCreatureSelection()
        {
            SetupChoice = SetupChoices.InvaderCreature;
            PhasesChoice = PhasesChoices.Idle;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.Creatures, Context.SelfCreature.Creature, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void InvaderItemSelection()
        {
            SetupChoice = SetupChoices.InvaderItem;
            PhasesChoice = PhasesChoices.Idle;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.Item, Context.SelfCreature.Item, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void InvaderEnchantSelection()
        {
            SetupChoice = SetupChoices.InvaderEnchant;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.EnchantCreature, null, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void InvaderPlayerEnchantSelection()
        {
            SetupChoice = SetupChoices.InvaderPlayerEnchant;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.EnchantPlayer, null, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void InvaderMapCreaturesSelection()
        {
            SetupChoice = SetupChoices.InvaderMapCreatures;
            CardSelectionScreen = new EditBookCardListFilterScreen(ActiveBookSelection, EditBookCardListFilterScreen.Filters.Creatures, null, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            PushScreen(CardSelectionScreen);
            sndButtonClick.Play();
        }

        private void SetInvaderPlayerCardsInHand(TextInput Sender, string InputValue)
        {
            int CardsInHand;
            int.TryParse(InputValue, out CardsInHand);
            while (Context.SelfCreature.Owner.ListCardInHand.Count < CardsInHand)
            {
                Context.SelfCreature.Owner.ListCardInHand.Add(new CreatureCard("Dummy"));
            }
            while (Context.SelfCreature.Owner.ListCardInHand.Count > CardsInHand)
            {
                Context.SelfCreature.Owner.ListCardInHand.RemoveAt(0);
            }
        }

        private void SetInvaderPlayerCardsInDeck(TextInput Sender, string InputValue)
        {
            int CardsInHand;
            int.TryParse(InputValue, out CardsInHand);
            while (Context.SelfCreature.Owner.ListCardInDeck.Count < CardsInHand)
            {
                Context.SelfCreature.Owner.ListCardInDeck.Add(new CreatureCard("Dummy"));
            }
            while (Context.SelfCreature.Owner.ListCardInDeck.Count > CardsInHand)
            {
                Context.SelfCreature.Owner.ListCardInDeck.RemoveAt(0);
            }
        }

        private void SetInvaderHPInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.SelfCreature.Creature.CurrentHP);
        }

        private void SetInvaderMaxHPInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.SelfCreature.Creature.MaxHP);
        }

        private void SetInvaderSTInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.SelfCreature.Creature.CurrentST);
        }

        private void SetInvaderSupportSTBonusInput(TextInput Sender, string InputValue)
        {
        }

        private void SetInvaderAirLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Air] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Air] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Air] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Air]);
        }

        private void SetInvaderEarthLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Earth] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Earth] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Earth] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(
                byte)CreatureCard.ElementalAffinity.Earth]);
        }

        private void SetInvaderFireLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Fire] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Fire] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Fire] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(
                byte)CreatureCard.ElementalAffinity.Fire]);
        }

        private void SetInvaderWaterLandsInput(TextInput Sender, string InputValue)
        {
            byte FinalValue;
            byte.TryParse(InputValue, out FinalValue);
            Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Water] = FinalValue;
            DicCreatureCountByElementType[CreatureCard.ElementalAffinity.Water] = (byte)(Context.SelfCreature.OwnerTeam.DicCreatureCountByElementType[(byte)CreatureCard.ElementalAffinity.Water] + Context.OpponentCreature.OwnerTeam.DicCreatureCountByElementType[(
                byte)CreatureCard.ElementalAffinity.Water]);
        }

        private void SetInvaderRankInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.SelfCreature.OwnerTeam.Rank);
        }

        private void SetInvaderGoldInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.SelfCreature.Owner.Gold);
        }

        private void SetInvaderLapInput(TextInput Sender, string InputValue)
        {
            int.TryParse(InputValue, out Context.SelfCreature.Owner.CompletedLaps);
        }

        #endregion

        #endregion

        #region Phases UI

        private bool UpdateBattleIntro(GameTime Frame)
        {
            if (BattleIntroTime >= 8)
            {
                return false;
            }

            if (BattleIntroTime >= 2 && Context.SelfCreature.Animation != null)
            {
                Context.SelfCreature.Animation.Update(Frame);
            }
            BattleIntroTime += Frame.ElapsedGameTime.TotalSeconds;
            return true;
        }

        private void IntroPhaseSelection()
        {
            PhasesChoice = PhasesChoices.IntroPhase;

            Context.SetBeforeBattle(InvaderCreature, DefenderCreature);
            Context.BattleTerritory.DefendingCreature = DefenderCreature.Creature;
            Context.BattleTerritory.PlayerOwner = DefenderCreature.Owner;
            Context.BattleTerritory.LandLevel = int.Parse(DefenderTerrainHPBonusInput.Text);

            Context.SelfCreature.Animation = new SimpleAnimation("Invader", "Invader", Context.SelfCreature.Creature.sprCard);
            Context.SelfCreature.Animation.Position = new Vector2(Constants.Width / 9, Constants.Height / 12);
            Context.SelfCreature.Animation.Scale = new Vector2(1f);
            Context.OpponentCreature.Animation = new SimpleAnimation("Defender", "Defender", Context.OpponentCreature.Creature.sprCard);
            Context.OpponentCreature.Animation.Position = new Vector2(Constants.Width - Context.OpponentCreature.Creature.sprCard.Width - Constants.Width / 9, Constants.Height / 12);
            Context.OpponentCreature.Animation.Scale = new Vector2(1f);

            Context.OpponentCreature.Creature.CurrentHP = int.Parse(DefenderHPInput.Text);
            Context.OpponentCreature.Creature.CurrentST = int.Parse(DefenderSTInput.Text);
            Context.OpponentCreature.BonusHP = 0;
            Context.OpponentCreature.BonusST = 0;
            Context.OpponentCreature.LandHP = 0;
            Context.OpponentCreature.DamageNeutralizedByOpponent = 0;
            Context.OpponentCreature.DamageReceived = 0;
            Context.OpponentCreature.DamageReflectedByOpponent = 0;
            Context.OpponentCreature.DamageReceivedIgnoreLandBonus = false;

            Context.SelfCreature.Creature.CurrentHP = int.Parse(InvaderHPInput.Text);
            Context.SelfCreature.Creature.CurrentST = int.Parse(InvaderSTInput.Text);
            Context.SelfCreature.BonusHP = 0;
            Context.SelfCreature.BonusST = 0;
            Context.SelfCreature.LandHP = 0;
            Context.SelfCreature.DamageNeutralizedByOpponent = 0;
            Context.SelfCreature.DamageReceived = 0;
            Context.SelfCreature.DamageReflectedByOpponent = 0;
            Context.SelfCreature.DamageReceivedIgnoreLandBonus = false;

            BattleIntroTime = 0;
            if (!Context.SelfCreature.Creature.UseCardAnimation)
            {
                BattleCardAnimation UnusedMoveInAnimation = new BattleCardAnimation(Context.SelfCreature.Creature.MoveInAnimationPath, Context.SelfCreature, true, true, false, null);
                UnusedMoveInAnimation.LoadOnBattleCard();
                Context.SelfCreature.Animation.Position = new Vector2(1750, 190);
            }

            sndButtonClick.Play();
        }

        private void BeginBattlePreparation(PreparationStops PreparationStop)
        {
            IntroPhaseSelection();
            Context.OpponentCreature.LandHP = int.Parse(DefenderTerrainHPBonusInput.Text) * 10;
            Context.OpponentCreature.BonusST = int.Parse(DefenderSupportSTBonusInput.Text) * 10;
            Context.SelfCreature.BonusST = int.Parse(InvaderSupportSTBonusInput.Text) * 10;
            StartBattlePreparation(PreparationStop);
        }

        private bool HasReachedPreparationStop()
        {
            switch (PreparationStop)
            {
                case PreparationStops.TerrainBonuses:
                    return true;

                case PreparationStops.DefenderCreatureModifiers:
                    return Preparation.StartedStep == SimulatedBattlePreparation.PreparationSteps.CreatureModifier && !Preparation.StartedStepIsInvaderTurn;

                case PreparationStops.DefenderEnchantModifiers:
                    return Preparation.StartedStep == SimulatedBattlePreparation.PreparationSteps.CreatureEnchantModifier && !Preparation.StartedStepIsInvaderTurn;

                case PreparationStops.DefenderItemModifiers:
                    return Preparation.StartedStep == SimulatedBattlePreparation.PreparationSteps.ItemModifier && !Preparation.StartedStepIsInvaderTurn;

                default:
                    return false;
            }
        }

        private void StartBattlePreparation(PreparationStops PreparationStop)
        {
            bool FirstCommit = !Context.BattleItemsCommitted;
            Preparation = new SimulatedBattlePreparation(Context);
            if (FirstCommit && Content != null)
            {
                Context.DrawMessage.ShowSuppression(Context.BattleSuppression, Context.CanUseEndBattleEffects);
            }
            this.PreparationStop = PreparationStop;
            PhasesChoice = PhasesChoices.Preparation;
            PhasesEnd = PhasesChoices.Preparation;
        }

        private void TerrainBonusesSelection()
        {
            BeginBattlePreparation(PreparationStops.TerrainBonuses);
        }

        private void DefenderCreatureModifiersSelection()
        {
            BeginBattlePreparation(PreparationStops.DefenderCreatureModifiers);
        }

        private void DefenderEnchantModifiersSelection()
        {
            BeginBattlePreparation(PreparationStops.DefenderEnchantModifiers);
        }

        private void DefenderItemModifiersSelection()
        {
            BeginBattlePreparation(PreparationStops.DefenderItemModifiers);
        }

        private void BoardBoostsSelection()
        {
            BeginBattlePreparation(PreparationStops.None);
        }

        private void AttackPhaseSelection()
        {
            BeginBattlePreparation(PreparationStops.None);
            foreach (SimpleAnimation AttackAnimation in ListAttackAnimation)
            {
                AttackAnimation.ActiveAnimation.Unload();
            }
            ListAttackAnimation.Clear();
            Context.ListActivatedEffect.Clear();
            PhasesEnd = PhasesChoices.AttackAnimation;
        }

        private void CounterPhaseSelection()
        {
            BeginBattlePreparation(PreparationStops.None);
            PhasesEnd = PhasesChoices.AttackAnimation;
        }

        private void ResultPhaseSelection()
        {
            sndButtonClick.Play();
        }

        #endregion

        public override void BeginDraw(CustomSpriteBatch g)
        {
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.GraphicsDevice.Clear(Color.Black);

            if (Context.SelfCreature.Animation != null)
            {
                Context.SelfCreature.Animation.BeginDraw(g);
            }
            if (Context.OpponentCreature.Animation != null)
            {
                Context.OpponentCreature.Animation.BeginDraw(g);
            }
            Context.AbilityPlayback.BeginDrawAnimation(g);

            switch (PhasesChoice)
            {
                case PhasesChoices.AttackAnimation:
                    if (ListAttackAnimation.Count > 0)
                    {
                        ListAttackAnimation[0].BeginDraw(g);
                    }
                    break;
            }

            g.End();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(ClearOptions.Target, Color.Black, 1, 0);
            switch (PhasesChoice)
            {
                case PhasesChoices.Idle:
                    ActionPanelBattle.DrawInvaderBattle(g, BattleAssets, Context);
                    ActionPanelBattle.DrawDefenderBattle(g, BattleAssets, Context);
                    break;

                case PhasesChoices.IntroPhase:
                    ActionPanelBattleIntroPhase.DrawIntro(g, BattleAssets, Context, BattleIntroTime);
                    break;

                case PhasesChoices.Preparation:
                case PhasesChoices.PrepareAttackPhase:
                case PhasesChoices.BattleResults:
                    ActionPanelBattle.DrawInvaderBattle(g, BattleAssets, Context);
                    ActionPanelBattle.DrawDefenderBattle(g, BattleAssets, Context);
                    Context.AbilityActivationDisplay.Draw(g, fntMenuText);
                    break;

                case PhasesChoices.AttackAnimation:
                    ActionPanelBattle.DrawInvaderBattle(g, BattleAssets, Context);
                    ActionPanelBattle.DrawDefenderBattle(g, BattleAssets, Context);
                    break;

                default:
                    ActionPanelBattle.DrawInvaderBattle(g, BattleAssets, Context);
                    ActionPanelBattle.DrawDefenderBattle(g, BattleAssets, Context);
                    break;
            }

            Context.AbilityPlayback.DrawAnimation(g);
            BattleDrawMessage Message = Context.DrawMessage;
            if (!Message.OnBothSides)
            {
                Message.Draw(g, fntMenuText, Content);
            }

            DrawSetupMenu(g);
            DrawPhaseSelectionMenu(g);
            foreach (IUIElement ActiveElement in ArrayMenuButton)
            {
                ActiveElement.Draw(g);
            }

            if (Message.OnBothSides)
            {
                Message.Draw(g, fntMenuText, Content);
            }
        }

        public void DrawSetupMenu(CustomSpriteBatch g)
        {
            int MenuHeight = ButtonHeight * SetupMenuItemsInvader;

            int X = 0;
            int Y = (Constants.Height - MenuHeight - HeaderHeight) / 2;
            DrawBox(g, new Vector2(X, Y), SetupMenuWidth, HeaderHeight, Color.Black);
            g.DrawStringCentered(fntMenuText, "Setup", new Vector2(X + SetupMenuWidth / 2, Y + HeaderHeight / 2), SorcererStreetMap.TextColor);

            Y += HeaderHeight;
            DrawBox(g, new Vector2(X, Y), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Creature", new Vector2(X + 5, Y + 1), SorcererStreetMap.TextColor);

            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Item", new Vector2(X + 5, Y + 1), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Enchant", new Vector2(X + 5, Y + 1), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Player Enchant", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Player Cards in hand", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Player Cards in deck", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader HP", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Max HP", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader ST", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Support ST Bonus", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Air Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Earth Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Fire Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Water Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Rank", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Gold", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Lap", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Invader Map Creatures", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);

            MenuHeight = ButtonHeight * SetupMenuItemsDefender;
            X = Constants.Width - SetupMenuWidth - ButtonsWidth;
            Y = (Constants.Height - MenuHeight - HeaderHeight) / 2;

            DrawBox(g, new Vector2(X, Y), SetupMenuWidth, HeaderHeight, Color.Black);
            g.DrawStringCentered(fntMenuText, "Setup", new Vector2(X + SetupMenuWidth / 2, Y + HeaderHeight / 2), SorcererStreetMap.TextColor);

            Y += HeaderHeight;
            DrawBox(g, new Vector2(X, Y), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Creature", new Vector2(X + 5, Y + 1), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Item", new Vector2(X + 5, Y + 1), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Enchant", new Vector2(X + 5, Y + 1), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Player Enchant", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Player Cards in hand", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Player Cards in deck", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender HP", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Max HP", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender ST", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Terrain HP Bonus", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Support ST Bonus", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Air Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Earth Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Fire Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Water Lands", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Rank", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Gold", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Defender Map Creatures", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Current Lap", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Current Round", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
            DrawBox(g, new Vector2(X + SetupMenuWidth, Y), ButtonsWidth, ButtonHeight, Color.White);
            DrawBox(g, new Vector2(X, Y += ButtonHeight), SetupMenuWidth, ButtonHeight, Color.White);
            g.DrawString(fntMenuText, "Terrain Type", new Vector2(X + 5, Y), SorcererStreetMap.TextColor);
        }

        public void DrawPhaseSelectionMenu(CustomSpriteBatch g)
        {
            int MenuHeight = ButtonHeight * PhaseMenuItems;

            int X = (Constants.Width - PhasesMenuWidth) / 2;
            int Y = (Constants.Height - MenuHeight - HeaderHeight) / 2;

            DrawBox(g, new Vector2(X, Y), PhasesMenuWidth, HeaderHeight, Color.Black);
            g.DrawStringCentered(fntMenuText, "Phases", new Vector2(X + PhasesMenuWidth / 2, Y + HeaderHeight / 2), SorcererStreetMap.TextColor);

            Y += HeaderHeight;
            DrawBox(g, new Vector2(X, Y), PhasesMenuWidth, MenuHeight, Color.White);
        }
    }
}
