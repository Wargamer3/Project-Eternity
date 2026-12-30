using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The person agrees to an AI behavior that waits for an agreement, such as Accompany or Stay Home.
    /// </summary>
    public sealed class AgreedBehaviorFavorEffect : FavorEffect
    {
        public const string AgreedBehaviorFavorEffectName = "Agreed Behavior Favor";

        private string _BehaviorName = "Accompany";

        public AgreedBehaviorFavorEffect()
            : base(AgreedBehaviorFavorEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            base.DoWrite(BW);
            BW.Write(_BehaviorName);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            AgreedBehaviorFavorEffect LoadedEffect = new AgreedBehaviorFavorEffect();
            LoadedEffect.ReadFavor(BR);
            LoadedEffect._BehaviorName = BR.ReadString();
            return LoadedEffect;
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Listener = Params.ActivationContext.Target;
            return Listener.AI.HasBehavior(_BehaviorName) && !Listener.Agreement.IsBoundTo(_BehaviorName);
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            ActivationContext.Target.Agreement.Agree(ActivationContext.User, _BehaviorName, ActivationContext.FavorTerms.Hours);
        }

        #region Properties

        [Category("Favor")]
        [Description("The name of the behavior, which the person must have in one of its behavior sets.")]
        [DefaultValue("Accompany")]
        public string BehaviorName
        {
            get
            {
                return _BehaviorName;
            }

            set
            {
                _BehaviorName = value;
            }
        }

        #endregion
    }
}
