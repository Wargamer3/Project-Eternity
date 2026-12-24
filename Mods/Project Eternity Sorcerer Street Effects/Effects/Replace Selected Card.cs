using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The selected card becomes a random card of a list.
    public sealed class ReplaceSelectedCardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Replace Selected Card";

        private const int ReplacementValueForAI = 55;//An item card costs about 60G.

        private List<string> _ListReplacementPath;

        public ReplaceSelectedCardEffect()
            : base(Name, false)
        {
            _ListReplacementPath = new List<string>();
        }

        public ReplaceSelectedCardEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ListReplacementPath = new List<string>();
        }

        protected override void Load(BinaryReader BR)
        {
            int ReplacementPathCount = BR.ReadInt32();
            for (int R = 0; R < ReplacementPathCount; ++R)
            {
                _ListReplacementPath.Add(BR.ReadString());
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ListReplacementPath.Count);
            foreach (string ReplacementPath in _ListReplacementPath)
            {
                BW.Write(ReplacementPath);
            }
        }

        public override bool CanActivate()
        {
            return _ListReplacementPath.Count > 0;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long CardValueChange = ReplacementValueForAI - SpellBoardValue.GetCardValueForAI(SpellContext.SelectedCard);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, CardValueChange));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            List<Card> ListCardInHand = TargetSpellContext.Target.ListCardInHand;
            int CardIndex = ListCardInHand.IndexOf(TargetSpellContext.SelectedCard);
            if (CardIndex < 0)
            {
                return null;
            }

            string CardPath = _ListReplacementPath[RandomHelper.Next(_ListReplacementPath.Count)];
            Card Replacement = Card.LoadCard(CardPath, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            ListCardInHand[CardIndex] = Replacement;
            return "Becomes " + Replacement.Name;
        }

        protected override BaseEffect DoCopy()
        {
            ReplaceSelectedCardEffect NewEffect = new ReplaceSelectedCardEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReplaceSelectedCardEffect SourceEffect = (ReplaceSelectedCardEffect)Copy;
            _ListReplacementPath = new List<string>(SourceEffect._ListReplacementPath);
        }

        #region Properties

        [Category("Effects")]
        [Description("Card paths, including the card folder. One of them is picked at random.")]
        public List<string> ListReplacementPath
        {
            get
            {
                return _ListReplacementPath;
            }
            set
            {
                _ListReplacementPath = value;
            }
        }

        #endregion
    }
}
