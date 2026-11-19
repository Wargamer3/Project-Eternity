using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetEffect : BaseEffect
    {
        protected internal SorcererStreetBattleParams Params;
        protected SorcererStreetBattleContext LocalContext { get; private set; }

        protected SorcererStreetEffect(string EffectTypeName, bool IsPassive)
            : this(EffectTypeName, IsPassive, null)
        {
        }

        protected SorcererStreetEffect(string EffectTypeName, bool IsPassive, SorcererStreetBattleParams Params)
            : base(EffectTypeName, IsPassive)
        {
            this.Params = Params;
        }

        public virtual void PreloadContent()
        {
        }

        public override void ExecuteEffect()
        {
            if (!IsPassive && HasExecuted)
            {
                return;
            }

            LocalContext = new SorcererStreetBattleContext(Params.GlobalContext);

            base.ExecuteEffect();

            if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && Params.RememberEffects && !string.IsNullOrEmpty(ActivationInfo))
            {
                Params.GlobalContext.ListActivatedEffect.Add(this);
            }
        }

        protected override void DoQuickLoad(BinaryReader BR, FormulaParser ActiveParser)
        {
        }

        protected override void DoQuickSave(BinaryWriter BW)
        {
        }

        protected override void DoReload(string ParamsID)
        {
            this.Params = SorcererStreetBattleParams.DicParams[ParamsID];
        }

        protected override void ReactivateEffect()
        {
            LocalContext = new SorcererStreetBattleContext(Params.GlobalContext);
            ActivationInfo = DoExecuteEffect();
        }
    }
}
