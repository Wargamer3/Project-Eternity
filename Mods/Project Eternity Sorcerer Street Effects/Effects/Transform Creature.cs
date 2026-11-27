using System;
using System.IO;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TransformCreatureEffect : SorcererStreetCreatureEffect
    {
        public enum Targets { Self, Opponent }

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
            _Target = (Targets)BR.ReadByte();
            _IsTemporary = BR.ReadBoolean();
            _TransformationCreatureFolder = BR.ReadString();
            int TransformationCreaturePathCount = BR.ReadInt32();
            List<string> ListTransformationCreaturePath = new List<string>();
            for (int C = 0; C < TransformationCreaturePathCount; C++)
            {
                ListTransformationCreaturePath.Add(BR.ReadString());
            }
            _ArrayTransformationCreaturePath = ListTransformationCreaturePath.ToArray();
        }

        protected override void Save(BinaryWriter BW)
        {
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

        public static void TransformSummonedCreature(SorcererStreetMap Map, TerrainSorcererStreet TargetTerritory, CreatureCard ReplacementCreature)
        {
            Player CreatureOwner = TargetTerritory.PlayerOwner;
            ReplacementCreature.Enchant = TargetTerritory.DefendingCreature.Enchant;
            ReplacementCreature.ClearAbilities();
            Map.RemoveSummonedCreature(TargetTerritory);
            Map.PlaceSpellCreature(TargetTerritory, CreatureOwner, ReplacementCreature);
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
                for (int C = 0; C < ArrayCreaturePath.Length; C++)
                {
                    string RelativePath = Path.GetRelativePath(CreatureFolder, ArrayCreaturePath[C]);
                    ArrayCreaturePath[C] = Path.ChangeExtension(RelativePath, null).Replace('\\', '/');
                }
            }

            CreatureCard[] ArrayTemplate = new CreatureCard[ArrayCreaturePath.Length];
            for (int T = 0; T < ArrayTemplate.Length; T++)
            {
                ArrayTemplate[T] = LoadCreatureTemplate(ArrayCreaturePath[T], false);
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


        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Target = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                Target = LocalContext.OpponentCreature;
            }
            bool RememberEffects = Params.RememberEffects;
            Params.RememberEffects = false;
            CreatureCard Template = SelectTransformation(Target.Creature);
            if (Template == null)
            {
                Params.RememberEffects = RememberEffects;
                return null;
            }

            if (LocalContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                CreatureCard OriginalCreature = Target.Creature;
                TerrainSorcererStreet ReplacedTerritory = Params.Map.GetTerrain(OriginalCreature.GamePiece.Position);
                if (ReplacedTerritory == null || ReplacedTerritory.DefendingCreature != OriginalCreature)
                {
                    Params.RememberEffects = RememberEffects;
                    return null;
                }
                CreatureCard ReplacementCreature = (CreatureCard)Template.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                TransformSummonedCreature(Params.Map, ReplacedTerritory, ReplacementCreature);
                Target.Creature = ReplacementCreature;
                if (LocalContext.SelfCreature != null && LocalContext.SelfCreature.Creature == OriginalCreature)
                {
                    LocalContext.SelfCreature.Creature = ReplacementCreature;
                }
                if (LocalContext.OpponentCreature != null && LocalContext.OpponentCreature.Creature == OriginalCreature)
                {
                    LocalContext.OpponentCreature.Creature = ReplacementCreature;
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
            Params.RememberEffects = RememberEffects;
            return "Transformed into " + Template.Name;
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

        private CreatureCard LoadCreatureTemplate(string CreaturePath, bool LoadBoardModel = true)
        {
            Microsoft.Xna.Framework.Content.ContentManager Content = GameScreen.ContentFallback;
            if (Params.Map != null && Params.Map.Content != null)
            {
                Content = Params.Map.Content;
            }
            return new CreatureCard(CreaturePath, Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget, LoadBoardModel);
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

        [Category("Transformation")]
        [Description("Allowed creature card paths. Matching Defensive selects only creatures sharing the source creature's element.")]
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

        [Category("Transformation")]
        [Description("Creature card folder for random modes when no paths are configured. Empty uses the full creature catalog.")]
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
        [Editor(typeof(TransformCreatureSelector), typeof(UITypeEditor))]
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
