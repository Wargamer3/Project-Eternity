using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetEachCreatureTargetType : SorcererStreetAutomaticTargetType
    {
        public static string Name = "Sorcerer Street Each Creature";

        private List<ElementalAffinity> _ListElement;
        private bool _DifferentElementFromLand = false;

        public SorcererStreetEachCreatureTargetType()
            : this(null)
        {
        }

        public SorcererStreetEachCreatureTargetType(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
            _ListElement = new List<ElementalAffinity>();
        }

        protected override void Load(BinaryReader BR)
        {
            int ListElementCount = BR.ReadByte();
            _ListElement.Clear();
            for (int E = 0; E < ListElementCount; ++E)
            {
                _ListElement.Add((ElementalAffinity)BR.ReadByte());
            }

            _DifferentElementFromLand = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_ListElement.Count);
            foreach (ElementalAffinity ActiveElement in _ListElement)
            {
                BW.Write((byte)ActiveElement);
            }

            BW.Write(_DifferentElementFromLand);
        }

        public override bool CanExecuteEffectOnTarget(BaseEffect ActiveSkillEffect)
        {
            return true;
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            SorcererStreetMap Map = Params.Map;
            SorcererStreetBattleContext GlobalContext = Params.GlobalContext;
            BattleCreatureInfo SourceSelfCreature = GlobalContext.SelfCreature;
            BattleCreatureInfo SourceOpponentCreature = GlobalContext.OpponentCreature;
            TerrainSorcererStreet SourceTerrain = GlobalContext.ActiveTerrain;
            Player SourcePlayer = Params.GlobalPlayerContext.ActivePlayer;
            int SourcePlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;

            List<TerrainSorcererStreet> ListCreatureTerritory = new List<TerrainSorcererStreet>(Map.ListSummonedCreature);
            List<CreatureCard> ListCreature = new List<CreatureCard>(ListCreatureTerritory.Count);
            foreach (TerrainSorcererStreet CreatureTerritory in ListCreatureTerritory)
            {
                ListCreature.Add(CreatureTerritory.DefendingCreature);
            }

            for (int C = 0; C < ListCreatureTerritory.Count; C++)
            {
                TerrainSorcererStreet CreatureTerritory = ListCreatureTerritory[C];
                CreatureCard EachCreature = ListCreature[C];
                if (CreatureTerritory.DefendingCreature != EachCreature || CreatureTerritory.PlayerOwner == null || !IsChosenCreature(EachCreature, CreatureTerritory))
                {
                    continue;
                }

                Player CreatureOwner = CreatureTerritory.PlayerOwner;
                int CreatureOwnerIndex = Map.ListPlayer.IndexOf(CreatureOwner);
                BattleCreatureInfo EachCreatureInfo = new BattleCreatureInfo(EachCreature, CreatureOwner, Map.DicTeam[CreatureOwner.TeamIndex]);
                EachCreatureInfo.PlayerIndex = CreatureOwnerIndex;
                GlobalContext.SelfCreature = EachCreatureInfo;
                GlobalContext.OpponentCreature = EachCreatureInfo;
                GlobalContext.ActiveTerrain = CreatureTerritory;
                Params.GlobalPlayerContext.SetPlayer(CreatureOwnerIndex, CreatureOwner);

                foreach (BaseEffect ActiveEffect in ListEffect)
                {
                    if (ActiveEffect.CanActivate())
                    {
                        ActiveEffect.Copy().ExecuteEffect();
                    }
                }
            }

            GlobalContext.SelfCreature = SourceSelfCreature;
            GlobalContext.OpponentCreature = SourceOpponentCreature;
            GlobalContext.ActiveTerrain = SourceTerrain;
            Params.GlobalPlayerContext.SetPlayer(SourcePlayerIndex, SourcePlayer);
        }

        private bool IsChosenCreature(CreatureCard EachCreature, TerrainSorcererStreet CreatureTerritory)
        {
            SorcererStreetBattleContext GlobalContext = Params.GlobalContext;
            ElementalAffinity[] ArrayCreatureAffinity = EachCreature.GetCurrentAbilities(GlobalContext.EffectActivationPhase).ArrayElementAffinity;
            if (_DifferentElementFromLand)
            {
                return !SorcererStreetElementRequirement.HasTerritoryAffinity(ArrayCreatureAffinity, GlobalContext.TerrainHolder.ListTerrainType[CreatureTerritory.TerrainTypeIndex]);
            }

            if (_ListElement.Count == 0)
            {
                return true;
            }

            foreach (ElementalAffinity CreatureAffinity in ArrayCreatureAffinity)
            {
                if (_ListElement.Contains(CreatureAffinity))
                {
                    return true;
                }
            }

            return false;
        }

        public override AutomaticSkillTargetType Copy()
        {
            SorcererStreetEachCreatureTargetType NewTarget = new SorcererStreetEachCreatureTargetType(Params);
            NewTarget._ListElement.AddRange(_ListElement);
            NewTarget._DifferentElementFromLand = _DifferentElementFromLand;
            return NewTarget;
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
            SorcererStreetEachCreatureTargetType SourceTarget = (SorcererStreetEachCreatureTargetType)Copy;
            _ListElement = new List<ElementalAffinity>(SourceTarget._ListElement);
            _DifferentElementFromLand = SourceTarget._DifferentElementFromLand;
        }

        #region Properties

        [Category("Target")]
        [Description("Only creatures with one of these elements. Empty means every creature.")]
        public List<ElementalAffinity> Elements
        {
            get
            {
                return _ListElement;
            }
            set
            {
                _ListElement = value;
            }
        }

        [Category("Target")]
        [Description("Only creatures whose element differs from the land they stand on. Replaces the element list.")]
        [DefaultValue(false)]
        public bool DifferentElementFromLand
        {
            get
            {
                return _DifferentElementFromLand;
            }
            set
            {
                _DifferentElementFromLand = value;
            }
        }

        #endregion
    }
}
