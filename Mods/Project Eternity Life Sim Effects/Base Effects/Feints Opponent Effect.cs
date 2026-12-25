using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character Feints its opponent for free, unless it is already off-guard, as part of an activity. A success opens it to several of the next attacks.
    public sealed class FeintsOpponentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Feints Opponent";

        private int _OpeningCount = 2;

        public FeintsOpponentEffect()
            : base(Name, false)
        {
        }

        public FeintsOpponentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OpeningCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OpeningCount);
        }

        public override bool CanActivate()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            FeintManeuver Feint = new FeintManeuver("Deception", _OpeningCount);
            return !BattleContext.Fight.TargetOffGuard(BattleContext.Self, BattleContext.Opponent, false) && Feint.CanUse(BattleContext.Self)
                && Feint.CanTarget(BattleContext.Fight, BattleContext.Self, BattleContext.Opponent);
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Fight.LastResult = string.Empty;
            new FeintManeuver("Deception", _OpeningCount).Apply(Params.BattleContext.Fight, Params.BattleContext.Self, Params.BattleContext.Opponent, RandomHelper.Next(20) + 1);
            return "Feint";
        }

        protected override BaseEffect DoCopy()
        {
            FeintsOpponentEffect NewEffect = new FeintsOpponentEffect(Params);
            NewEffect._OpeningCount = _OpeningCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            FeintsOpponentEffect CopyEffect = (FeintsOpponentEffect)Copy;
            _OpeningCount = CopyEffect._OpeningCount;
        }

        #region Properties

        [Category("Feint")]
        [Description("How many of the next attacks of the character the opponent is off-guard against on a success.")]
        [DefaultValue(2)]
        public int OpeningCount
        {
            get
            {
                return _OpeningCount;
            }
            set
            {
                _OpeningCount = value;
            }
        }

        #endregion
    }
}
