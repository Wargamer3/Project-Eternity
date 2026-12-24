using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Uses the creatures of some elements as items.
    /// </summary>
    public sealed class SupportElementsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Support Elements";
        private const int AISummonScore = 10;
        private const int AITerrainChangeScore = 10;
        private const int AIExchangeScore = 10;
        private const int AIHandKeepScore = 15;

        private List<CreatureCard.ElementalAffinity> _ListElement;

        public SupportElementsEffect()
            : this(null)
        {
        }

        public SupportElementsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ListElement = new List<CreatureCard.ElementalAffinity>();
        }

        protected override void Load(BinaryReader BR)
        {
            int ListElementCount = BR.ReadInt32();
            _ListElement = new List<CreatureCard.ElementalAffinity>(ListElementCount);
            for (int E = 0; E < ListElementCount; E++)
            {
                _ListElement.Add((CreatureCard.ElementalAffinity)BR.ReadByte());
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ListElement.Count);
            foreach (CreatureCard.ElementalAffinity SavedElementalAffinity in _ListElement)
            {
                BW.Write((byte)SavedElementalAffinity);
            }
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.SummonScore += AISummonScore;
            ExpectedCreatureState.TerrainChangeScore += AITerrainChangeScore;
            ExpectedCreatureState.ExchangeScore += AIExchangeScore;
            ExpectedCreatureState.HandKeepScore += AIHandKeepScore;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ListSupportElement.AddRange(_ListElement);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            SupportElementsEffect NewEffect = new SupportElementsEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SupportElementsEffect Source = (SupportElementsEffect)Copy;
            _ListElement = new List<CreatureCard.ElementalAffinity>(Source._ListElement);
        }

        #region Properties

        [Category("Effects")]
        [Description("The elements of the creatures that can be used as items.")]
        public List<CreatureCard.ElementalAffinity> ListElement
        {
            get
            {
                return _ListElement;
            }
            set
            {
                _ListElement = value;
            }
        }

        #endregion
    }
}
