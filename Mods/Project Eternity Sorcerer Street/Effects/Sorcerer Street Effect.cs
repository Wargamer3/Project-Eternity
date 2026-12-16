using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetEffect : BaseEffect
    {
        public SorcererStreetBattleParams Params;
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

        // Lets an effect make a choice the spell animation shows, after the spell is confirmed and before any effect executes.
        public virtual void MakeChoiceBeforeSpellAnimation()
        {
        }

        // Runs once per execution, after the base class has checked that the effect was not already used and before it starts the following skills.
        protected sealed override string DoExecuteEffect()
        {
            LocalContext = new SorcererStreetBattleContext(Params.GlobalContext);

            string EffectActivationInfo = DoExecuteSorcererStreetEffect();

            if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && Params.RememberEffects && !string.IsNullOrEmpty(EffectActivationInfo))
            {
                Params.GlobalContext.ListActivatedEffect.Add(this);
            }

            return EffectActivationInfo;
        }

        /// <returns>Activation info used for logs and shown as the ability's text in battle.</returns>
        protected abstract string DoExecuteSorcererStreetEffect();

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
            ActivationInfo = DoExecuteSorcererStreetEffect();
        }
    }
}
