using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PenetrateEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Penetrate";

        public ElementalAffinity[] ArrayAffinity;

        public PenetrateEffect()
            : base(Name, false)
        {
            ArrayAffinity = new ElementalAffinity[0];
        }

        public PenetrateEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            ArrayAffinity = new ElementalAffinity[0];
        }

        protected override void Load(BinaryReader BR)
        {
            int ArrayAffinityLength = BR.ReadByte();
            ArrayAffinity = new ElementalAffinity[ArrayAffinityLength];
            for (int A = 0; A < ArrayAffinityLength; ++A)
            {
                ArrayAffinity[A] = (ElementalAffinity)BR.ReadByte();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)ArrayAffinity.Length);
            for (int A = 0; A < ArrayAffinity.Length; ++A)
            {
                BW.Write((byte)ArrayAffinity[A]);
            }
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            if (Abilities.ArrayPenetrateAffinity == null || ArrayAffinity.Length == 0)
            {
                Abilities.ArrayPenetrateAffinity = ArrayAffinity;
            }
            else if (Abilities.ArrayPenetrateAffinity.Length > 0)
            {
                List<ElementalAffinity> ListPenetratedAffinity = new List<ElementalAffinity>(Abilities.ArrayPenetrateAffinity);
                ListPenetratedAffinity.AddRange(ArrayAffinity);
                Abilities.ArrayPenetrateAffinity = ListPenetratedAffinity.ToArray();
            }

            if (ArrayAffinity.Length == 0)
            {
                return "Penetrates All";
            }

            return "Penetrates " + string.Join(", ", ArrayAffinity);
        }

        protected override BaseEffect DoCopy()
        {
            PenetrateEffect NewEffect = new PenetrateEffect(Params);

            NewEffect.ArrayAffinity = ArrayAffinity;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PenetrateEffect NewEffect = (PenetrateEffect)Copy;

            ArrayAffinity = NewEffect.ArrayAffinity;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute("Opponent creature elements affected. An empty list enables unrestricted penetration."),
        DefaultValueAttribute("")]
        public ElementalAffinity[] Lands
        {
            get
            {
                return ArrayAffinity;
            }
            set
            {
                ArrayAffinity = value;
            }
        }

        #endregion
    }
}
