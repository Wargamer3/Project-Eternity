using System;
using System.IO;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using System.Collections.Generic;
#if !WINDOWS_UAP
using System.Windows.Forms.Design;
#endif
using ProjectEternity.Core.Item;
#if !WINDOWS_UAP
using ProjectEternity.Core.Editor;
#endif

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AddCardEffect : SorcererStreetEffect
    {

        public static string Name = "Sorcerer Street Add Card";

        private string _CardName;
#if !WINDOWS_UAP
        public class CardSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                if (provider.GetService(typeof(IWindowsFormsEditorService)) == null)
                {
                    return value;
                }

                List<string> ListSelectedCardPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCards);
                if (ListSelectedCardPath == null || ListSelectedCardPath.Count == 0)
                {
                    return value;
                }

                string CardPath = Path.GetRelativePath("Content/Sorcerer Street", ListSelectedCardPath[0]);
                return Path.ChangeExtension(CardPath, null).Replace('\\', '/');
            }
        }
#endif

        public AddCardEffect()
            : base(Name, false)
        {
            _CardName = string.Empty;
        }

        public AddCardEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _CardName = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _CardName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CardName);
        }


        public override bool CanActivate()
        {
            return !string.IsNullOrWhiteSpace(_CardName);
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;
            long EstimatedAddedCardValue = 0;
            if (ResourceEstimates.TargetHandSize < 6)
            {
                EstimatedAddedCardValue = 25;
            }

            ResourceEstimates.AddCardValueToSpellScore(EstimatedAddedCardValue, out bool CardValueAdded);

            return CardValueAdded;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Card CardToAdd = Card.LoadCard(_CardName, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            LocalContext.SelfCreature.Owner.ListCardInHand.Add(CardToAdd);
            return "Add " + _CardName;
        }

        protected override BaseEffect DoCopy()
        {
            AddCardEffect NewEffect = new AddCardEffect(Params);

            NewEffect._CardName = _CardName;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AddCardEffect CopyRequirement = (AddCardEffect)Copy;

            _CardName = CopyRequirement._CardName;
        }

        #region Properties

#if !WINDOWS_UAP
        [Editor(typeof(CardSelector), typeof(UITypeEditor))]
#endif
        [CategoryAttribute(""),
        DescriptionAttribute("Card path including its card folder."),
        DefaultValueAttribute(0)]
        public string CardName
        {
            get
            {
                return _CardName;
            }
            set
            {
                _CardName = value;
            }
        }

        #endregion
    }
}
