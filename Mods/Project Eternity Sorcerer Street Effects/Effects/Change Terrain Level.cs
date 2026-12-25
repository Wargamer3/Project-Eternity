using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeTerrainLevelEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Change Terrain Level";

        private int _LevelIncrease;

        public ChangeTerrainLevelEffect()
            : base(Name, false)
        {
            _LevelIncrease = 1;
        }

        public ChangeTerrainLevelEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LevelIncrease = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LevelIncrease);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
                return true;
            }

            CardAbilities CreatureAbilities = ExpectedCreatureState.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            Player.PlayerAbilities TerrainOwnerAbilities = ExpectedCreatureState.Owner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);

            if (_LevelIncrease < 0 && (CreatureAbilities.LandLevelDowngradeLock || Params.Map.GetGlobalCreatureAbilities().ProtectTerritoryLevel))
            {
                return true;
            }

            if (!TerrainOwnerAbilities.LandLevelLock && !CreatureAbilities.LandLevelLock)
            {
                ExpectedCreatureState.LandLevel = GetNewLandLevel(ExpectedCreatureState.LandLevel);
            }

            return true;
        }

        private int GetNewLandLevel(int LandLevel)
        {
            return Convert.ToInt32(Math.Clamp(LandLevel + Convert.ToInt64(_LevelIncrease), 1, 5));
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (_LevelIncrease < 0 && Params.GlobalContext.GetGlobalAbilities().ProtectTerritoryLevel)
            {
                return "Land level change prevented";
            }

            TerrainSorcererStreet ActiveTerrain = LocalContext.ActiveTerrain;
            if (ActiveTerrain.PlayerOwner != null && ActiveTerrain.PlayerOwner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LandLevelLock)
            {
                return "Land level change prevented";
            }
            if (ActiveTerrain.DefendingCreature != null)
            {
                CardAbilities DefenderAbilities = ActiveTerrain.DefendingCreature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
                if (DefenderAbilities.LandLevelLock || (_LevelIncrease < 0 && DefenderAbilities.LandLevelDowngradeLock))
                {
                    return "Land level change prevented";
                }
            }

            int PreviousLandLevel = ActiveTerrain.LandLevel;
            ActiveTerrain.LandLevel = GetNewLandLevel(ActiveTerrain.LandLevel);
            if (Params.Map != null)
            {
                Params.Map.UpdateTotalMagic();
            }

            if (ActiveTerrain.LandLevel < PreviousLandLevel)
            {
                return "Land level fell by " + (PreviousLandLevel - ActiveTerrain.LandLevel);
            }

            return "Land level rose by " + (ActiveTerrain.LandLevel - PreviousLandLevel);
        }

        protected override BaseEffect DoCopy()
        {
            ChangeTerrainLevelEffect NewEffect = new ChangeTerrainLevelEffect(Params);

            NewEffect._LevelIncrease = _LevelIncrease;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeTerrainLevelEffect NewEffect = (ChangeTerrainLevelEffect)Copy;

            _LevelIncrease = NewEffect._LevelIncrease;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public int LevelIncrease
        {
            get
            {
                return _LevelIncrease;
            }
            set
            {
                _LevelIncrease = value;
            }
        }

        #endregion
    }
}
