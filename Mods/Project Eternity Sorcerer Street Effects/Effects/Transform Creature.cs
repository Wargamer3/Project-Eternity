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
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
#if !WINDOWS_UAP
using ProjectEternity.Core.Editor;
#endif

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TransformCreatureEffect : SorcererStreetCreatureEffect
    {
        public const string Random = "Random";
        public const string RandomDifferent = "Random Different";
        public const string MatchingDefensive = "Matching Defensive";
        public const string RandomDragon = "Random Dragon";
        public const string Opponent = "Opponent";
        public const string HighestMHPCreature = "Highest MHP creature in play";

        public static string Name = "Sorcerer Street Transform Creature";

        private string _CreatureName;
        private Targets _Target;
        private bool _IsTemporary;//Transform back after battle
        private CreatureCard[] ArrayRandomTemplate;
        private string[] _ArrayTransformationCreaturePath;
        private string _TransformationCreatureFolder = string.Empty;
        private const string SerializedVersion = "$TransformCreature:2";
#if !WINDOWS_UAP
        public class CreatureSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                IWindowsFormsEditorService svc = (IWindowsFormsEditorService) provider.GetService(typeof(IWindowsFormsEditorService));
                if (svc != null)
                {
                    List<string> Items = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCardsCreatures, "Select a creature", false, Random, RandomDifferent, MatchingDefensive, RandomDragon, Opponent, HighestMHPCreature);
                    if (Items != null)
                    {
                        if (Items[0] == Random || Items[0] == RandomDifferent || Items[0] == MatchingDefensive || Items[0] == RandomDragon || Items[0] == Opponent || Items[0] == HighestMHPCreature)
                        {
                            value = Items[0];
                        }
                        else
                        {
                            value = Items[0].Substring(0, Items[0].Length - 4).Substring(39);
                        }
                    }
                }
                return value;
            }
        }
#endif

        public enum Targets { Self, Opponent }

        public TransformCreatureEffect()
            : base(Name, false)
        {
            _ArrayTransformationCreaturePath = Array.Empty<string>();
            _CreatureName = string.Empty;
        }

        public TransformCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ArrayTransformationCreaturePath = Array.Empty<string>();
            _CreatureName = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _CreatureName = BR.ReadString();
            bool HasTransformationSettings = _CreatureName == SerializedVersion;
            if (HasTransformationSettings)
            {
                _CreatureName = BR.ReadString();
            }
            _Target = (Targets)BR.ReadByte();
            _IsTemporary = BR.ReadBoolean();
            if (HasTransformationSettings)
            {
                _TransformationCreatureFolder = BR.ReadString();
                int TransformationCreaturePathCount = BR.ReadInt32();
                List<string> ListTransformationCreaturePath = new List<string>();
                for (int Index = 0; Index < TransformationCreaturePathCount; Index++)
                {
                    ListTransformationCreaturePath.Add(BR.ReadString());
                }
                _ArrayTransformationCreaturePath = ListTransformationCreaturePath.ToArray();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(SerializedVersion);
            BW.Write(_CreatureName);
            BW.Write((byte)_Target);
            BW.Write(_IsTemporary);
            BW.Write(_TransformationCreatureFolder);
            BW.Write(_ArrayTransformationCreaturePath.Length);
            foreach (string TransformationCreaturePath in _ArrayTransformationCreaturePath)
            {
                BW.Write(TransformationCreaturePath);
            }
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override void PreloadContent()
        {
            if (ArrayRandomTemplate != null || (_CreatureName != MatchingDefensive && _CreatureName != RandomDifferent && _CreatureName != Random && _CreatureName != RandomDragon))
            {
                return;
            }
            if (_CreatureName == MatchingDefensive && _ArrayTransformationCreaturePath.Length == 0)
            {
                ArrayRandomTemplate = Array.Empty<CreatureCard>();
                return;
            }

            string[] ArrayCreaturePath = _ArrayTransformationCreaturePath;
            if (ArrayCreaturePath.Length == 0)
            {
                string CreatureFolder = Path.Combine("Content", "Sorcerer Street", "Creature Cards");
                ArrayCreaturePath = Directory.GetFiles(Path.Combine(CreatureFolder, _TransformationCreatureFolder), "*.pec", SearchOption.AllDirectories);
                Array.Sort(ArrayCreaturePath, StringComparer.OrdinalIgnoreCase);
                for (int Index = 0; Index < ArrayCreaturePath.Length; Index++)
                {
                    string RelativePath = Path.GetRelativePath(CreatureFolder, ArrayCreaturePath[Index]);
                    ArrayCreaturePath[Index] = Path.ChangeExtension(RelativePath, null).Replace('\\', '/');
                }
            }

            CreatureCard[] ArrayTemplate = new CreatureCard[ArrayCreaturePath.Length];
            for (int Index = 0; Index < ArrayTemplate.Length; Index++)
            {
                ArrayTemplate[Index] = LoadCreatureTemplate(ArrayCreaturePath[Index]);
            }
            ArrayRandomTemplate = ArrayTemplate;
        }

        public List<CreatureCard> DifferentCreatures(CreatureCard Original)
        {
            List<CreatureCard> ListTransformationCreature = new List<CreatureCard>();
            if (_CreatureName != RandomDifferent || Original == null)
            {
                return ListTransformationCreature;
            }

            PreloadContent();
            foreach (CreatureCard TransformationCreature in ArrayRandomTemplate)
            {
                if (TransformationCreature.Rarity != Card.CardRarities.Extra && !string.Equals(TransformationCreature.Path, Original.Path, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(TransformationCreature.Name, Original.Name, StringComparison.OrdinalIgnoreCase))
                {
                    ListTransformationCreature.Add(TransformationCreature);
                }
            }
            return ListTransformationCreature;
        }

        public List<CreatureCard> MatchingDefensiveCreatures(CreatureCard Original)
        {
            List<CreatureCard> ListTransformationCreature = new List<CreatureCard>();
            if (_CreatureName != MatchingDefensive || Original == null)
            {
                return ListTransformationCreature;
            }

            CreatureCard.ElementalAffinity[] ArrayOriginalElement = Original.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity;
            PreloadContent();
            foreach (CreatureCard TransformationCreature in ArrayRandomTemplate)
            {
                CardAbilities TransformationAbilities = TransformationCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
                foreach (CreatureCard.ElementalAffinity Element in TransformationAbilities.ArrayElementAffinity)
                {
                    if (Array.IndexOf(ArrayOriginalElement, Element) >= 0)
                    {
                        ListTransformationCreature.Add(TransformationCreature);
                        break;
                    }
                }
            }
            return ListTransformationCreature;
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            if (_IsTemporary)
            {
                return false;
            }

            IReadOnlyList<CreatureCard> ListTransformationCreature;
            switch (_CreatureName)
            {
                case RandomDifferent:
                    ListTransformationCreature = DifferentCreatures(ExpectedCreatureState.Creature);
                    break;

                case MatchingDefensive:
                    ListTransformationCreature = MatchingDefensiveCreatures(ExpectedCreatureState.Creature);
                    break;

                case Random:
                    PreloadContent();
                    ListTransformationCreature = ArrayRandomTemplate;
                    break;

                case Opponent:
                case RandomDragon:
                case HighestMHPCreature:
                    return false;

                default:
                    ListTransformationCreature = new List<CreatureCard> { LoadCreatureTemplate(_CreatureName) };
                    break;
            }

            if (ListTransformationCreature.Count == 0)
            {
                return false;
            }

            long TotalHP = 0;
            long TotalMaxHP = 0;
            long TotalST = 0;
            foreach (CreatureCard TransformationCreature in ListTransformationCreature)
            {
                TotalHP += TransformationCreature.CurrentHP;
                TotalMaxHP += TransformationCreature.MaxHP;
                TotalST += TransformationCreature.CurrentST;
            }
            ExpectedCreatureState.HP = Convert.ToInt32(TotalHP / ListTransformationCreature.Count);
            ExpectedCreatureState.MaxHP = Convert.ToInt32(TotalMaxHP / ListTransformationCreature.Count);
            ExpectedCreatureState.ST = Convert.ToInt32(TotalST / ListTransformationCreature.Count);
            return true;
        }


        protected override string DoExecuteEffect()
        {
            BattleCreatureInfo Target = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                Target = LocalContext.OpponentCreature;
            }
            bool RememberEffects = Params.RememberEffects;
            Params.RememberEffects = false;
            try
            {
                CreatureCard Template = SelectTransformation(Target.Creature);
                if (Template == null)
                {
                    return null;
                }

                if (LocalContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
                {
                    CreatureCard Original = Target.Creature;
                    TerrainSorcererStreet Territory = Params.Map.GetTerrain(Original.GamePiece.Position);
                    if (Territory == null || Territory.DefendingCreature != Original)
                    {
                        return null;
                    }
                    CreatureCard Replacement = (CreatureCard)Template.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                    Params.Map.TransformSummonedCreature(Territory, Replacement);
                    Target.Creature = Replacement;
                    if (LocalContext.SelfCreature != null && LocalContext.SelfCreature.Creature == Original)
                    {
                        LocalContext.SelfCreature.Creature = Replacement;
                    }
                    if (LocalContext.OpponentCreature != null && LocalContext.OpponentCreature.Creature == Original)
                    {
                        LocalContext.OpponentCreature.Creature = Replacement;
                    }
                }
                else if (_Target == Targets.Self)
                {
                    Params.ReplaceSelfCreature(Template, _IsTemporary);
                }
                else
                {
                    Params.ReplaceOtherCreature(Template, _IsTemporary);
                }
                return "Transformed into " + Template.Name;
            }
            finally
            {
                Params.RememberEffects = RememberEffects;
            }
        }

        private CreatureCard SelectTransformation(CreatureCard Original)
        {
            IReadOnlyList<CreatureCard> ListTransformationCreature;
            switch (_CreatureName)
            {
                case Opponent:
                    return LocalContext.OpponentCreature.Creature;

                case HighestMHPCreature:
                    ListTransformationCreature = GetHighestMaxHPCreatures();
                    break;

                case RandomDifferent:
                    ListTransformationCreature = DifferentCreatures(Original);
                    break;

                case MatchingDefensive:
                    ListTransformationCreature = MatchingDefensiveCreatures(Original);
                    break;

                case Random:
                    PreloadContent();
                    ListTransformationCreature = ArrayRandomTemplate;
                    break;

                case RandomDragon:
                    PreloadContent();
                    List<CreatureCard> ListDragon = new List<CreatureCard>();
                    foreach (CreatureCard TransformationCreature in ArrayRandomTemplate)
                    {
                        if (TransformationCreature.Subtype == "Dragon")
                        {
                            ListDragon.Add(TransformationCreature);
                        }
                    }
                    ListTransformationCreature = ListDragon;
                    break;

                default:
                    return LoadCreatureTemplate(_CreatureName);
            }
            if (ListTransformationCreature.Count == 0)
            {
                return null;
            }
            return ListTransformationCreature[RandomHelper.Next(ListTransformationCreature.Count)];
        }

        private CreatureCard LoadCreatureTemplate(string CreaturePath)
        {
            Microsoft.Xna.Framework.Content.ContentManager Content = GameScreen.ContentFallback;
            if (Params.Map != null && Params.Map.Content != null)
            {
                Content = Params.Map.Content;
            }
            return new CreatureCard(CreaturePath, Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
        }

        private List<CreatureCard> GetHighestMaxHPCreatures()
        {
            int HighestMaxHP = int.MinValue;
            List<CreatureCard> ListHighestMaxHPCreature = new List<CreatureCard>();
            foreach (TerrainSorcererStreet Territory in LocalContext.ListSummonedCreature)
            {
                CreatureCard SummonedCreature = Territory.DefendingCreature;
                if (SummonedCreature == null)
                {
                    continue;
                }
                if (SummonedCreature.MaxHP > HighestMaxHP)
                {
                    HighestMaxHP = SummonedCreature.MaxHP;
                    ListHighestMaxHPCreature.Clear();
                }
                if (SummonedCreature.MaxHP == HighestMaxHP)
                {
                    ListHighestMaxHPCreature.Add(SummonedCreature);
                }
            }
            return ListHighestMaxHPCreature;
        }

        protected override BaseEffect DoCopy()
        {
            TransformCreatureEffect NewEffect = new TransformCreatureEffect(Params);

            NewEffect._CreatureName = _CreatureName;
            NewEffect._Target = _Target;
            NewEffect._IsTemporary = _IsTemporary;

            NewEffect._ArrayTransformationCreaturePath = (string[])_ArrayTransformationCreaturePath.Clone();
            NewEffect._TransformationCreatureFolder = _TransformationCreatureFolder;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TransformCreatureEffect NewEffect = (TransformCreatureEffect)Copy;

            _CreatureName = NewEffect._CreatureName;
            _Target = NewEffect._Target;
            _IsTemporary = NewEffect._IsTemporary;

            _ArrayTransformationCreaturePath = (string[])NewEffect._ArrayTransformationCreaturePath.Clone();
            _TransformationCreatureFolder = NewEffect._TransformationCreatureFolder;
            ArrayRandomTemplate = null;
        }

        private static string[] CopyTransformationCreaturePaths(string[] ArrayTransformationCreaturePath)
        {
            string[] ArrayCopy = new string[ArrayTransformationCreaturePath.Length];
            Array.Copy(ArrayTransformationCreaturePath, ArrayCopy, ArrayTransformationCreaturePath.Length);
            return ArrayCopy;
        }

        #region Properties

        [Category("Transformation"), Description("Allowed creature card paths. Matching Defensive selects only creatures sharing the source creature's element.")]
        public string[] ArrayTransformationCreaturePath
        {
            get
            {
                return CopyTransformationCreaturePaths(_ArrayTransformationCreaturePath);
            }
            set
            {
                _ArrayTransformationCreaturePath = CopyTransformationCreaturePaths(value);
                ArrayRandomTemplate = null;
            }
        }

        [Category("Transformation"), Description("Creature card folder for random modes when no paths are configured. Empty uses the full creature catalog.")]
        public string TransformationCreatureFolder
        {
            get
            {
                return _TransformationCreatureFolder;
            }
            set
            {
                _TransformationCreatureFolder = value;
                ArrayRandomTemplate = null;
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(CreatureSelector), typeof(UITypeEditor))]
#endif
        [CategoryAttribute(""),
        DescriptionAttribute("The creature card path."),
        DefaultValueAttribute(0)]
        public string CreatureName
        {
            get
            {
                return _CreatureName;
            }
            set
            {
                _CreatureName = value;
                ArrayRandomTemplate = null;
            }
        }

        [CategoryAttribute(""),
        DescriptionAttribute("The Target."),
        DefaultValueAttribute(0)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [CategoryAttribute(""),
        DescriptionAttribute("The Target."),
        DefaultValueAttribute(0)]
        public bool IsTemporary
        {
            get
            {
                return _IsTemporary;
            }
            set
            {
                _IsTemporary = value;
            }
        }

        #endregion
    }
}
