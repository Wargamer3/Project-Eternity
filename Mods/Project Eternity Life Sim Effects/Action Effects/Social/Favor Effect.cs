using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Something a person can do for someone who asks for it, threatens them or lies to them. The target of the activation context does it, for its user.
    /// </summary>
    public abstract class FavorEffect : ActionEffect
    {
        private int _Difficulty;
        private double _Hours = 8d;

        protected FavorEffect(string EffectTypeName)
            : base(EffectTypeName)
        {
        }

        // Makes the speaker the one the favor is for and the listener the one who does it, on the terms the favor is usually done.
        public static void Prepare(CharacterCapability Favor, PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            EffectActivationContext Context = Speaker.SharedMapContex.ActivationContext;
            Context.ActivatedAction = Favor;
            Context.User = Speaker;
            Context.Target = Listener;
            Context.FavorTerms.Clear();
            Favor.Init(Speaker.SharedMapContex);
            foreach (ActionEffect ActiveEffect in Favor.ListActionEffect)
            {
                ActiveEffect.OnEquip();
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Difficulty);
            BW.Write(_Hours);
        }

        protected void ReadFavor(BinaryReader BR)
        {
            _Difficulty = BR.ReadInt32();
            _Hours = BR.ReadDouble();
        }

        // Whoever wants the favor learns its terms.
        public override void OnEquip()
        {
            Params.ActivationContext.FavorTerms.Raise(_Difficulty, _Hours);
        }

        // Asked for through Request, Coerce or Lie.
        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
        }

        #region Properties

        [Category("Favor")]
        [Description("What is added to the DC of the person asked: 0 for something simple, 2 for a hard favor, 5 for a very hard one, 10 for an outrageous one, and less than 0 for an easy one.")]
        [DefaultValue(0)]
        public int Difficulty
        {
            get
            {
                return _Difficulty;
            }

            set
            {
                _Difficulty = value;
            }
        }

        [Category("Favor")]
        [Description("How many hours of the world someone who agrees goes along with it.")]
        [DefaultValue(8d)]
        public double Hours
        {
            get
            {
                return _Hours;
            }

            set
            {
                _Hours = value;
            }
        }

        #endregion
    }
}
