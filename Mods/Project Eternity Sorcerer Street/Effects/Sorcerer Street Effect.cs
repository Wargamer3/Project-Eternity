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

        public virtual void MakeChoiceBeforeSpellAnimation()
        {
        }

        protected sealed override string DoExecuteEffect()
        {
            LocalContext = new SorcererStreetBattleContext(Params.GlobalContext);

            string EffectActivationInfo = DoExecuteSorcererStreetEffect();

            if (Params.RememberEffects && !string.IsNullOrEmpty(EffectActivationInfo))
            {
                Params.GlobalContext.ListActivatedEffect.Add(this);
            }

            return EffectActivationInfo;
        }

        protected abstract string DoExecuteSorcererStreetEffect();

        public Player GetSelfPlayer()
        {
            return LocalContext.SelfCreature.Owner;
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
            ActivationInfo = DoExecuteSorcererStreetEffect();
        }
    }
}
