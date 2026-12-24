using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Every player close to the land loses a part of their magic.
    public sealed class NearbyGoldLossEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Nearby Gold Loss";

        private int _Distance = 3;
        private int _Percent = 50;

        public NearbyGoldLossEffect()
            : base(Name, false)
        {
        }

        public NearbyGoldLossEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Distance = BR.ReadInt32();
            _Percent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Distance);
            BW.Write(_Percent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            foreach (Player NearbyPlayer in Params.Map.ListPlayer)
            {
                if (NearbyPlayer.TeamIndex < 0 || NearbyPlayer.Gold <= 0)
                {
                    continue;
                }

                TerrainSorcererStreet PlayerLand = Params.Map.GetTerrain(NearbyPlayer.GamePiece.Position);
                if (SpellBoardValue.GetDistance(PlayerLand, LocalContext.ActiveTerrain) < _Distance)
                {
                    NearbyPlayer.Gold -= NearbyPlayer.Gold * _Percent / 100;
                }
            }

            return "Nearby players lose " + _Percent + "% of their magic";
        }

        protected override BaseEffect DoCopy()
        {
            NearbyGoldLossEffect NewEffect = new NearbyGoldLossEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            NearbyGoldLossEffect SourceEffect = (NearbyGoldLossEffect)Copy;
            _Distance = SourceEffect._Distance;
            _Percent = SourceEffect._Percent;
        }

        #region Properties

        [Category("Effects")]
        [Description("Players at fewer spaces than this from the land lose magic.")]
        [DefaultValue(3)]
        public int Distance
        {
            get
            {
                return _Distance;
            }
            set
            {
                _Distance = value;
            }
        }

        [Category("Effects")]
        [Description("Percentage of their magic the players lose.")]
        [DefaultValue(50)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
