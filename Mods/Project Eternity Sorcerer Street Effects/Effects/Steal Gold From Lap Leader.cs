using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Steals gold from the enemy with the most laps, for each lap the spell user is behind.
    /// </summary>
    public sealed class StealGoldFromLapLeaderEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Steal Gold From Lap Leader";

        private int _GoldPerLap = 100;

        public StealGoldFromLapLeaderEffect()
            : this(null)
        {
        }

        public StealGoldFromLapLeaderEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GoldPerLap = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GoldPerLap);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            Player LapLeader = GetLapLeader(SpellContext.SpellUser);
            if (LapLeader != null)
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(2L * GetStolenGold(SpellContext.SpellUser, LapLeader));
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            Player LapLeader = GetLapLeader(SpellUser);
            if (LapLeader == null)
            {
                return null;
            }

            int StolenGold = GetStolenGold(SpellUser, LapLeader);
            LapLeader.Gold -= StolenGold;
            SpellUser.Gold += StolenGold;
            Params.Map.UpdateTotalMagic();
            return "Steal " + StolenGold + "G from " + LapLeader.Name;
        }

        private Player GetLapLeader(Player SpellUser)
        {
            Player LapLeader = null;
            foreach (Player EnemyPlayer in Params.Map.ListPlayer)
            {
                if (EnemyPlayer.TeamIndex < 0 || EnemyPlayer.TeamIndex == SpellUser.TeamIndex || EnemyPlayer.CompletedLaps <= SpellUser.CompletedLaps)
                {
                    continue;
                }

                if (LapLeader == null || EnemyPlayer.CompletedLaps > LapLeader.CompletedLaps)
                {
                    LapLeader = EnemyPlayer;
                }
            }

            return LapLeader;
        }

        private int GetStolenGold(Player SpellUser, Player LapLeader)
        {
            return Math.Clamp((LapLeader.CompletedLaps - SpellUser.CompletedLaps) * _GoldPerLap, 0, Math.Max(0, LapLeader.Gold));
        }

        protected override BaseEffect DoCopy()
        {
            StealGoldFromLapLeaderEffect NewEffect = new StealGoldFromLapLeaderEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StealGoldFromLapLeaderEffect Source = (StealGoldFromLapLeaderEffect)Copy;
            _GoldPerLap = Source._GoldPerLap;
        }

        #region Properties

        [Category("Effects")]
        [Description("The gold stolen for each lap of difference.")]
        [DefaultValue(100)]
        public int GoldPerLap
        {
            get
            {
                return _GoldPerLap;
            }
            set
            {
                _GoldPerLap = value;
            }
        }

        #endregion
    }
}
