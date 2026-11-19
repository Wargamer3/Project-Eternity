using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ManualSkillActivationSorcererStreet : ManualSkillTarget
    {
        private SorcererStreetBattleParams _Params;
        protected SorcererStreetBattleParams Params
        {
            get
            {
                return _Params;
            }
        }

        protected ManualSkillActivationSorcererStreet(string TargetType, bool MustBeUsedAlone, SorcererStreetBattleParams Params)
            : base(TargetType, MustBeUsedAlone)
        {
            _Params = Params;
        }

        protected override void DoReload(string ParamsID)
        {
            _Params = SorcererStreetBattleParams.DicParams[ParamsID];
        }
    }
}
