using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.SorcererStreetScreen;
using static ProjectEternity.Core.Operators;

namespace ProjectEternity.UnitTests.SorcererStreetTests
{
    [TestClass]
    public class SorcererStreetBattleEffectsTests
    {
        [ClassInitialize]
        public static void ClassInit(TestContext context)
        {
        }

        [TestInitialize()]
        public void Initialize()
        {
        }

        [DataTestMethod]
        [DataRow(ChangeStatsEffect.Stats.FinalST, SignOperators.MinusEqual, "10", "ST-10")]
        [DataRow(ChangeStatsEffect.Stats.FinalST, SignOperators.MultiplicatedEqual, "2", "ST+20")]
        [DataRow(ChangeStatsEffect.Stats.BaseST, SignOperators.PlusEqual, "100", "ST+80")]
        [DataRow(ChangeStatsEffect.Stats.FinalST, SignOperators.Equal, "40", "ST=40")]
        [DataRow(ChangeStatsEffect.Stats.BaseST, SignOperators.Equal, "20", "ST=20")]
        [DataRow(ChangeStatsEffect.Stats.BaseST, SignOperators.Equal, "120", "ST=100")]
        [DataRow(ChangeStatsEffect.Stats.BaseST, SignOperators.PlusEqual, "0", "ST+0")]
        [DataRow(ChangeStatsEffect.Stats.FinalHP, SignOperators.Equal, "50", "HP=50")]
        [DataRow(ChangeStatsEffect.Stats.FinalHP, SignOperators.MinusEqual, "100", "HP-40")]
        [DataRow(ChangeStatsEffect.Stats.BaseHP, SignOperators.PlusEqual, "100", "HP+10")]
        [DataRow(ChangeStatsEffect.Stats.BaseHP, SignOperators.Equal, "30", "HP=30")]
        [DataRow(ChangeStatsEffect.Stats.BaseHP, SignOperators.Equal, "100", "HP=40")]
        [DataRow(ChangeStatsEffect.Stats.BaseHP, SignOperators.PlusEqual, "0", "HP+0")]
        [DataRow(ChangeStatsEffect.Stats.MaxHP, SignOperators.PlusEqual, "10", "MHP+10 HP+10")]
        [DataRow(ChangeStatsEffect.Stats.MaxHPWithoutHealing, SignOperators.PlusEqual, "10", "MHP+10")]
        [DataRow(ChangeStatsEffect.Stats.MaxHPWithoutHealing, SignOperators.Equal, "20", "MHP-20 HP-10")]
        public void ChangeStatsReportsTheAppliedChangeInBattle(ChangeStatsEffect.Stats Stat, SignOperators SignOperator, string Value, string ExpectedMessage)
        {
            SorcererStreetBattleContext Battle = new SorcererStreetBattleContext();
            Battle.EffectActivationPhase = SorcererStreetBattleContext.EffectActivationPhases.Battle;
            Battle.SelfCreature.Creature = new CreatureCard(40, 20) { CurrentHP = 30 };
            Battle.SelfCreature.LandHP = 10;
            SorcererStreetBattleParams BattleParams = new SorcererStreetBattleParams(Battle);
            BattleParams.ActiveParser = new SorcererStreetFormulaParser(BattleParams);

            ChangeStatsEffect Effect = new ChangeStatsEffect(BattleParams) { Stat = Stat, SignOperator = SignOperator, Value = Value };
            Effect.ExecuteEffect();

            Assert.AreEqual(1, Battle.ListActivatedEffect.Count);
            Assert.AreEqual(ExpectedMessage, Battle.ListActivatedEffect[0].ActivationInfo);
        }

        [TestMethod]
        public void TestManualActivationHPBonus()
        {
            CreatureCard DummyInvaderCard = new CreatureCard(40, 20);
            CreatureCard DummyDefenderCard = new CreatureCard(40, 20);
            SorcererStreetTestHelper.PrepareCreature(DummyInvaderCard);
            SorcererStreetTestHelper.PrepareCreature(DummyDefenderCard);

            SorcererStreetBattleContext GlobalSorcererStreetBattleContext = new SorcererStreetBattleContext();

            GlobalSorcererStreetBattleContext.SelfCreature.Creature = DummyInvaderCard;
            GlobalSorcererStreetBattleContext.OpponentCreature.Creature = DummyDefenderCard;

            GlobalSorcererStreetBattleContext.SelfCreature.Creature.InitBattleBonuses();
            GlobalSorcererStreetBattleContext.OpponentCreature.Creature.InitBattleBonuses();

            GlobalSorcererStreetBattleContext.SelfCreature.BonusHP = 0;
            GlobalSorcererStreetBattleContext.OpponentCreature.BonusHP = 0;
            GlobalSorcererStreetBattleContext.SelfCreature.BonusST = 0;
            GlobalSorcererStreetBattleContext.OpponentCreature.BonusST = 0;

            SorcererStreetBattleParams BattleParams = new SorcererStreetBattleParams(GlobalSorcererStreetBattleContext);
            BattleParams.ActiveParser = new SorcererStreetFormulaParser(BattleParams);
            ChangeStatsEffect SkillEffect = new ChangeStatsEffect(BattleParams);
            SkillEffect.Stat = ChangeStatsEffect.Stats.FinalHP;
            SkillEffect.Value = "30";
            BaseSkillRequirement Requirement = new SorcererStreetCreaturePhaseRequirement(BattleParams);
            AutomaticSkillTargetType Target = new SorcererStreetSelfTargetType(BattleParams);

            BaseAutomaticSkill HPIncreaseSkill = new BaseAutomaticSkill();
            HPIncreaseSkill.Name = "Dummy";
            HPIncreaseSkill.ListSkillLevel.Add(new BaseSkillLevel());
            HPIncreaseSkill.CurrentLevel = 1;

            BaseSkillActivation NewActivation = new BaseSkillActivation();
            HPIncreaseSkill.CurrentSkillLevel.ListActivation.Add(NewActivation);

            NewActivation.ListRequirement.Add(Requirement);

            NewActivation.ListEffect.Add(SkillEffect);
            NewActivation.ListEffectTargetReal.Add(new List<AutomaticSkillTargetType>());
            NewActivation.ListEffectTargetReal[0].Add(Target);

            HPIncreaseSkill.AddSkillEffectsToTarget(Requirement.SkillRequirementName);

            Assert.AreEqual(DummyInvaderCard.CurrentHP + 30, GlobalSorcererStreetBattleContext.SelfCreature.FinalHP);
        }

        [TestMethod]
        public void TestCreatureModifierPhaseSkillActivation()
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

            SorcererStreetBattleParams BattleParams = new SorcererStreetBattleParams(DummyMap.GlobalSorcererStreetBattleContext);

            TerrainSorcererStreet DummyTerrain = DummyMap.GetTerrain(DummyPlayer2.GamePiece.Position);
            DummyTerrain.DefendingCreature = DummyDefenderCard;
            DummyTerrain.PlayerOwner = DummyPlayer2;

            var Context = DummyMap.GlobalSorcererStreetBattleContext;
            Context.SetBattleTerritory(DummyTerrain);
            Context.SetBeforeBattle(
                new BattleCreatureInfo(DummyInvaderCard, DummyPlayer1, null) { PlayerIndex = 0 },
                new BattleCreatureInfo(DummyDefenderCard, DummyPlayer2, null) { PlayerIndex = 1 });

            BattleParams.ActiveParser = new SorcererStreetFormulaParser(BattleParams);
            BaseEffect SkillEffect = new ChangeStatsEffect(BattleParams)
            {
                Stat = ChangeStatsEffect.Stats.FinalHP,
                Value = "30"
            };
            BaseSkillRequirement Requirement = new SorcererStreetCreaturePhaseRequirement(BattleParams);
            AutomaticSkillTargetType Target = new SorcererStreetSelfTargetType(BattleParams);

            BaseAutomaticSkill HPIncreaseSkill = new BaseAutomaticSkill();
            HPIncreaseSkill.Name = "Dummy";
            HPIncreaseSkill.ListSkillLevel.Add(new BaseSkillLevel());
            HPIncreaseSkill.CurrentLevel = 1;

            BaseSkillActivation NewActivation = new BaseSkillActivation();
            HPIncreaseSkill.CurrentSkillLevel.ListActivation.Add(NewActivation);

            NewActivation.ListRequirement.Add(Requirement);

            NewActivation.ListEffect.Add(SkillEffect);
            NewActivation.ListEffectTargetReal.Add(new List<AutomaticSkillTargetType>());
            NewActivation.ListEffectTargetReal[0].Add(Target);

            DummyInvaderCard.ListActiveSkill.Add(HPIncreaseSkill);

            List<SkillActivationContext> ListActivation = Context.SkillActivation.GetAvailableActivation(ActionPanelBattleCreatureModifierPhase.RequirementName);
            Assert.AreEqual(1, ListActivation.Count);
            foreach (SkillActivationContext Activation in ListActivation)
            {
                Context.SkillActivation.ActivateSkill(Activation);
            }

            Assert.AreEqual(DummyInvaderCard.CurrentHP + 30, DummyMap.GlobalSorcererStreetBattleContext.SelfCreature.FinalHP);
            Assert.AreEqual(DummyDefenderCard.CurrentHP, Context.OpponentCreature.FinalHP);
        }

        private static SorcererStreetMap CreateDummyMap()
        {
            SorcererStreetMap DummyMap = new SorcererStreetMap();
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
