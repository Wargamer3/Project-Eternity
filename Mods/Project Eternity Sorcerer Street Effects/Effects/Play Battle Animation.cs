using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayBattleAnimationEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Play Battle Animation";

        private int _Damage;

        private string _AnimationPath = "Sorcerer Street/Default";

        public PlayBattleAnimationEffect()
            : base(Name, false)
        {
        }

        public PlayBattleAnimationEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Damage = BR.ReadInt32();
            if (_Damage == int.MinValue)
            {
                _Damage = BR.ReadInt32();
                AnimationPath = BR.ReadString();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(int.MinValue);
            BW.Write(_Damage);
            BW.Write(AnimationPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LocalContext.OpponentCreature.DamageReceived = Damage;
            Params.GlobalContext.QueueBattleAnimation(LocalContext.OpponentCreature, AnimationPath);

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            PlayBattleAnimationEffect NewEffect = new PlayBattleAnimationEffect(Params);
            NewEffect._Damage = _Damage;
            NewEffect.AnimationPath = AnimationPath;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            _Damage = ((PlayBattleAnimationEffect)Copy)._Damage;
            AnimationPath = ((PlayBattleAnimationEffect)Copy).AnimationPath;
        }

        #region Properties

        [Category("Presentation")]
        [Description("The animation played on the selected combatant.")]
        [DefaultValue("Sorcerer Street/Default")]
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

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public int Damage
        {
            get
            {
                return _Damage;
            }
            set
            {
                _Damage = value;
            }
        }

        #endregion
    }
}
