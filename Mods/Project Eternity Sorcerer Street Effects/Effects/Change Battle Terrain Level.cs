using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeBattleTerrainLevelEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Change Battle Terrain Level";

        private int _LevelChange = -1;
        private string _AnimationPath = string.Empty;

        public ChangeBattleTerrainLevelEffect()
            : base(Name, false)
        {
        }

        public ChangeBattleTerrainLevelEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LevelChange = BR.ReadInt32();
            _AnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LevelChange);
            BW.Write(_AnimationPath);
        }

        public override bool CanActivate()
        {
            return _LevelChange != 0;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            TerrainSorcererStreet Terrain = LocalContext.ActiveTerrain;

            BattleCreatureInfo Defender = Context.DefenderCreature;
            if ((Terrain.DefendingCreature != null && Terrain.DefendingCreature != Defender.Creature) || (Terrain.PlayerOwner != null && Terrain.PlayerOwner != Defender.Owner))
            {
                return null;
            }

            int PreviousLandLevel = Terrain.LandLevel;
            int NewLandLevel = Convert.ToInt32(Math.Clamp(PreviousLandLevel + Convert.ToInt64(_LevelChange), 1, 5));
            if (NewLandLevel == PreviousLandLevel)
            {
                return null;
            }

            bool LandLevelProtected = IsLandLevelProtected(Context, Defender);
            if (!LandLevelProtected)
            {
                Terrain.LandLevel = NewLandLevel;
                if (Params.Map != null)
                {
                    Params.Map.UpdateTotalMagic();
                }
            }

            if (LandLevelProtected)
            {
                QueueLandLevelAnimation(Context);
                return "Battle terrain level is protected";
            }

            string LandLevelMessage = "Land level rose by " + (NewLandLevel - PreviousLandLevel);
            if (NewLandLevel < PreviousLandLevel)
            {
                LandLevelMessage = "Land level fell by " + (PreviousLandLevel - NewLandLevel);
            }

            // Queued with the animation so the message shows when the ability's results are presented.
            Context.AbilityPlayback.QueueBattleMessage(LocalContext.SelfCreature, LandLevelMessage);
            QueueLandLevelAnimation(Context);
            return LandLevelMessage;
        }

        private void QueueLandLevelAnimation(SorcererStreetBattleContext Context)
        {
            if (!string.IsNullOrWhiteSpace(_AnimationPath))
            {
                Context.AbilityPlayback.QueueBattleAnimation(LocalContext.SelfCreature, _AnimationPath);
            }
        }

        private bool IsLandLevelProtected(SorcererStreetBattleContext Context, BattleCreatureInfo Defender)
        {
            bool LoweringLandLevel = _LevelChange < 0;

            if (LoweringLandLevel && Context.GetGlobalAbilities().ProtectTerritoryElementAndLevel)
            {
                return true;
            }

            CardAbilities DefenderAbilities = Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            if (DefenderAbilities.LandLevelLock || (LoweringLandLevel && DefenderAbilities.LandLevelDowngradeLock))
            {
                return true;
            }

            return Defender.Owner != null && Defender.Owner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LandLevelLock;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeBattleTerrainLevelEffect NewEffect = new ChangeBattleTerrainLevelEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeBattleTerrainLevelEffect Source = (ChangeBattleTerrainLevelEffect)Copy;
            _LevelChange = Source._LevelChange;
            _AnimationPath = Source._AnimationPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The amount added to the battle terrain level. Negative values lower it.")]
        [DefaultValue(-1)]
        public int LevelChange
        {
            get
            {
                return _LevelChange;
            }
            set
            {
                _LevelChange = value;
            }
        }

        [Category("Animation")]
        [Description("The animation played when the creature attempts to change the battle terrain level.")]
        [DefaultValue("")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = value;
            }
        }

        #endregion
    }
}
