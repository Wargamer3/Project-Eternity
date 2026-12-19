using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.UnitTests.SorcererStreetTests
{
    [TestClass]
    [DoNotParallelize]
    public class SorcererStreetBattleTests
    {
        [ClassInitialize]
        public static void ClassInit(TestContext context)
        {
        }

        [TestInitialize()]
        public void Initialize()
        {
        }

        [TestMethod]
        public void TestBattlePhaseLoad()
        {
            CreatureCard DummyInvaderCard = new CreatureCard(40, 20);
            CreatureCard DummyDefenderCard = new CreatureCard(40, 20);
            SorcererStreetTestHelper.PrepareCreature(DummyInvaderCard);
            SorcererStreetTestHelper.PrepareCreature(DummyDefenderCard);
            Player DummyPlayer1 = new Player("Player 1", "Human", "Host", false, 0, true, Color.Blue, new List<Card>() { DummyInvaderCard });
            Player DummyPlayer2 = new Player("Player 2", "Human", "Host", false, 0, true, Color.Blue, new List<Card>() { DummyDefenderCard });

            SorcererStreetMap DummyMap = CreateDummyMap();
            SorcererStreetTestHelper.GiveCharacter(DummyPlayer1);
            SorcererStreetTestHelper.GiveCharacter(DummyPlayer2);
            DummyMap.AddPlayer(DummyPlayer1);
            DummyMap.AddPlayer(DummyPlayer2);
            DummyMap.DicTeam.Add(0, new Team(0));
            DummyMap.DicTeam[0].ListPlayer.AddRange(new[] { DummyPlayer1, DummyPlayer2 });

            TerrainSorcererStreet DummyTerrain = DummyMap.GetTerrain(DummyPlayer2.GamePiece.Position);
            DummyTerrain.DefendingCreature = DummyDefenderCard;
            DummyTerrain.PlayerOwner = DummyPlayer2;

            ActionPanelBattleIntroPhase BattleIntroPhase = new ActionPanelBattleIntroPhase(DummyMap, 0, DummyInvaderCard);
            BattleIntroPhase.OnSelect();

            Assert.AreEqual(DummyInvaderCard, DummyMap.GlobalSorcererStreetBattleContext.SelfCreature.Creature);
            Assert.AreEqual(DummyDefenderCard, DummyMap.GlobalSorcererStreetBattleContext.OpponentCreature.Creature);

            Assert.AreEqual(DummyInvaderCard.CurrentHP, DummyMap.GlobalSorcererStreetBattleContext.SelfCreature.FinalHP);
            Assert.AreEqual(DummyDefenderCard.CurrentHP, DummyMap.GlobalSorcererStreetBattleContext.OpponentCreature.FinalHP);

            Assert.AreEqual(DummyInvaderCard.CurrentST, DummyMap.GlobalSorcererStreetBattleContext.SelfCreature.FinalST);
            Assert.AreEqual(DummyDefenderCard.CurrentST, DummyMap.GlobalSorcererStreetBattleContext.OpponentCreature.FinalST);
        }

        [TestMethod]
        public void TestBattlePhaseWithoutBonuses()
        {
            CreatureCard DummyInvaderCard = new CreatureCard(40, 20);
            CreatureCard DummyDefenderCard = new CreatureCard(40, 20);
            SorcererStreetTestHelper.PrepareCreature(DummyInvaderCard);
            SorcererStreetTestHelper.PrepareCreature(DummyDefenderCard);
            Player DummyPlayer1 = new Player("Player 1", "Human", "Host", false, 0, true, Color.Blue, new List<Card>() { DummyInvaderCard });
            Player DummyPlayer2 = new Player("Player 2", "Human", "Host", false, 0, true, Color.Blue, new List<Card>() { DummyDefenderCard });

            SorcererStreetMap DummyMap = CreateDummyMap();
            SorcererStreetTestHelper.GiveCharacter(DummyPlayer1);
            SorcererStreetTestHelper.GiveCharacter(DummyPlayer2);
            DummyMap.AddPlayer(DummyPlayer1);
            DummyMap.AddPlayer(DummyPlayer2);
            DummyMap.DicTeam.Add(0, new Team(0));
            DummyMap.DicTeam[0].ListPlayer.AddRange(new[] { DummyPlayer1, DummyPlayer2 });

            TerrainSorcererStreet DummyTerrain = DummyMap.GetTerrain(DummyPlayer2.GamePiece.Position);
            DummyTerrain.DefendingCreature = DummyDefenderCard;
            DummyTerrain.PlayerOwner = DummyPlayer2;

            ActionPanelBattleIntroPhase BattleIntroPhase = new ActionPanelBattleIntroPhase(DummyMap, 0, DummyInvaderCard);
            BattleIntroPhase.OnSelect();

            bool PreviousAnimations = ActionPanelBattleAttackPhase.PlayAnimations;
            ActionPanelBattleAttackPhase.PlayAnimations = false;
            try
            {
                DummyMap.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelBattlePreparationPhase(DummyMap, null));
                GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1));
                for (int FrameIndex = 0; FrameIndex < 100 && !(DummyMap.ListActionMenuChoice.Last() is ActionPanelBattleAttackPhase); FrameIndex++)
                {
                    DummyMap.ListActionMenuChoice.Last().DoUpdate(Frame);
                }
                Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), out ActionPanelBattleAttackPhase BattleAttackPhase);

                Assert.AreEqual(DummyInvaderCard, BattleAttackPhase.FirstAttacker.Creature);
                Assert.AreEqual(DummyDefenderCard, BattleAttackPhase.SecondAttacker.Creature);

                Assert.AreEqual(40, BattleAttackPhase.FirstAttacker.Creature.CurrentHP);
                Assert.AreEqual(40, BattleAttackPhase.SecondAttacker.Creature.CurrentHP);
                SorcererStreetTestHelper.ApplyAttack(new SimulatedBattleAttack(DummyMap.GlobalSorcererStreetBattleContext, BattleAttackPhase.FirstAttacker, BattleAttackPhase.SecondAttacker));
                Assert.AreEqual(40, BattleAttackPhase.FirstAttacker.Creature.CurrentHP);
                Assert.AreEqual(20, BattleAttackPhase.SecondAttacker.Creature.CurrentHP);

                SorcererStreetTestHelper.ApplyAttack(new SimulatedBattleAttack(DummyMap.GlobalSorcererStreetBattleContext, BattleAttackPhase.SecondAttacker, BattleAttackPhase.FirstAttacker));
                Assert.AreEqual(20, BattleAttackPhase.FirstAttacker.Creature.CurrentHP);
                Assert.AreEqual(20, BattleAttackPhase.SecondAttacker.Creature.CurrentHP);
            }
            finally { ActionPanelBattleAttackPhase.PlayAnimations = PreviousAnimations; }
        }

        [DataTestMethod]
        [DataRow(false, 20, 20)]
        [DataRow(true, 40, 0)]
        public void LiveAttackPhaseChecksForSecondAttackBeforeCounter(bool AttackTwice, int InvaderHP, int DefenderHP)
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            bool PreviousAnimations = ActionPanelBattleAttackPhase.PlayAnimations;
            ActionPanelBattleAttackPhase.PlayAnimations = false;
            try
            {
                Player InvaderOwner = Map.ListPlayer[0];
                Player DefenderOwner = Map.ListPlayer[1];
                CreatureCard Invader = new CreatureCard(40, 20);
                CreatureCard Defender = new CreatureCard(40, 20);
                SorcererStreetTestHelper.PrepareCreature(Invader);
                SorcererStreetTestHelper.PrepareCreature(Defender);
                Invader.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).AttackTwice = AttackTwice;
                SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
                Battle.SetBeforeBattle(new BattleCreatureInfo(Invader, InvaderOwner, Map.DicTeam[0]),
                    new BattleCreatureInfo(Defender, DefenderOwner, Map.DicTeam[1]));
                Battle.InvaderHPBar = Battle.InvaderCreature.FinalHP;
                Battle.InvaderSTBar = Battle.InvaderCreature.FinalST;
                Battle.DefenderHPBar = Battle.DefenderCreature.FinalHP;
                Battle.DefenderSTBar = Battle.DefenderCreature.FinalST;

                ActionPanelBattleAttackPhase Attack = new ActionPanelBattleAttackPhase(Map, null);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Attack);
                GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1));
                // The attack panel stays under the panels of each attack's steps and leaves once no creature attacks any more.
                for (int FrameIndex = 0; FrameIndex < 120 && Map.ListActionMenuChoice.GetActionPanels().Contains(Attack); FrameIndex++)
                {
                    Map.ListActionMenuChoice.Last().DoUpdate(Frame);
                }

                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelBattleEndPhase));
                Assert.AreEqual(InvaderHP, Invader.CurrentHP);
                Assert.AreEqual(DefenderHP, Defender.CurrentHP);
            }
            finally
            {
                ActionPanelBattleAttackPhase.PlayAnimations = PreviousAnimations;
                Map.Unload();
            }
        }

        private static SorcererStreetMap CreateDummyMap()
        {
            SorcererStreetMap DummyMap = new SorcererStreetMap();
            DummyMap.TerrainHolder.ListTerrainType.AddRange(new List<string>() { "Void", "Neutral", "Fire", "Water", "Earth", "Air", "Multi-Element", "Castle" });
            DummyMap.GameTurn = 1;
            DummyMap.LayerManager.ListLayer.Add(new MapLayer(DummyMap, 0));
            DummyMap.ListGameScreen = new List<GameScreens.GameScreen>();
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain = new TerrainSorcererStreet[20, 20];
            for (int X = 0; X < 20; ++X)
            {
                for (int Y = 0; Y < 20; ++Y)
                {
                    DummyMap.LayerManager.ListLayer[0].ArrayTerrain[X, Y] = new TerrainSorcererStreet(X, Y, DummyMap.TileSize.X, DummyMap.TileSize.Y, 0, 0, 0, 1);
                }
            }

            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 0].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[1, 0].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[2, 0].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[3, 0].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 0].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 1].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 2].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 3].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 4].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 5].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[3, 5].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[2, 5].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[1, 5].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 5].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 4].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 3].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 2].TerrainTypeIndex = 2;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 1].TerrainTypeIndex = 2;

            SorcererStreetTestHelper.UseDeathmatchRule(DummyMap);
            DummyMap.Init();

            return DummyMap;
        }
    }
}
