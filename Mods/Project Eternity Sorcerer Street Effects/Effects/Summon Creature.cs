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
    public sealed class SummonCreatureEffect : SorcererStreetEffect
    {
        public enum EmplacementTypes { OldMovementPosition, PlayerPosition, RandomVacant, ChoseVacant }
        public enum SummonTypes { Clone, Specific }//Clone stats of user


        public static string Name = "Sorcerer Street Summon Creature";
        private const int SourceLandEffectiveness = 4;
        private const int HighLevelEffectiveness = 7;
        private const int MinimumHighLevel = 2;

        public EmplacementTypes _EmplacementType;
        public SummonTypes _SummonType;
        public string _CreatureName;
        private CreatureCard CreatureTemplate;
#if !WINDOWS_UAP
        public class CreatureSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                IWindowsFormsEditorService svc = (IWindowsFormsEditorService)provider.GetService(typeof(IWindowsFormsEditorService));

                if (svc != null)
                {
                    List<string> ListSelectedItem = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCardsCreatures);
                    if (ListSelectedItem != null)
                    {
                        value = ListSelectedItem[0].Substring(0, ListSelectedItem[0].Length - 4).Substring(39);
                    }
                }
                return value;
            }
        }
#endif


        public SummonCreatureEffect()
            : base(Name, false)
        {
            _CreatureName = string.Empty;
            _SummonType = SummonTypes.Specific;
            _EmplacementType = EmplacementTypes.PlayerPosition;
        }

        public SummonCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _CreatureName = string.Empty;
            _SummonType = SummonTypes.Specific;
            _EmplacementType = EmplacementTypes.PlayerPosition;
        }

        protected override void Load(BinaryReader BR)
        {
            _EmplacementType = (EmplacementTypes)BR.ReadByte();
            _SummonType = (SummonTypes)BR.ReadByte();

            if (_SummonType != SummonTypes.Clone)
            {
                _CreatureName = BR.ReadString();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_EmplacementType);
            BW.Write((byte)_SummonType);
            if (_SummonType != SummonTypes.Clone)
            {
                BW.Write(_CreatureName);
            }
        }

        public override bool CanActivate()
        {
            //A simulated battle has no board to put a creature on.
            if (Params.Map == null)
            {
                return false;
            }

            if (_EmplacementType == EmplacementTypes.RandomVacant)
            {
                return GetVacantTerritories(Params.Map).Count > 0;
            }
            if (_EmplacementType == EmplacementTypes.PlayerPosition)
            {
                TerrainSorcererStreet PlayerTerritory = Params.Map.GetTerrain(Params.GlobalSpellContext.Target.GamePiece.Position);
                return GetVacantTerritories(Params.Map).Contains(PlayerTerritory);
            }
            return true;
        }

        private bool IsSummonDestinationWorthAI(SpellActivationContext SpellContext, TerrainSorcererStreet Destination)
        {
            SorcererStreetMap Map = Params.Map;
            CardAbilities SummonedAbilities = CreatureTemplate.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            if (!BattleTerrainBonuses.HasMatchingElement(SummonedAbilities, Map.TerrainHolder.ListTerrainType[Destination.TerrainTypeIndex]))
            {
                return false;
            }

            int Effectiveness = Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness;
            if (Effectiveness >= SourceLandEffectiveness && SpellContext.TerritoryAbility != null
                && BattleTerrainBonuses.HasMatchingElement(SummonedAbilities, Map.TerrainHolder.ListTerrainType[SpellContext.TerritoryAbility.Terrain.TerrainTypeIndex]))
            {
                return false;
            }

            return Effectiveness < HighLevelEffectiveness || Destination.LandLevel >= MinimumHighLevel;
        }

        public static bool IsVacantCreatureLand(SorcererStreetMap Map, TerrainSorcererStreet Territory)
        {
            return Territory != null && Territory.DefendingCreature == null && Territory.PlayerOwner == null && Territory.TerrainTypeIndex < Map.TerrainHolder.ListTerrainType.Count
                && TerrainSorcererStreet.IsCreatureLand(Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex]);
        }

        public static List<TerrainSorcererStreet> GetVacantTerritories(SorcererStreetMap Map)
        {
            List<TerrainSorcererStreet> ListVacantTerritory = new List<TerrainSorcererStreet>();
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet ActiveTerritory in ActiveLayer.ArrayTerrain)
                {
                    if (IsVacantCreatureLand(Map, ActiveTerritory))
                    {
                        ListVacantTerritory.Add(ActiveTerritory);
                    }
                }
            }

            return ListVacantTerritory;
        }

        public override void PreloadContent()
        {
            if (_SummonType == SummonTypes.Specific && _CreatureName != "Random" && CreatureTemplate == null)
            {
                CreatureTemplate = new CreatureCard(_CreatureName, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            }
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long EstimatedGoldValue = 0;
            if (_SummonType != SummonTypes.Specific || _CreatureName == "Random")
            {
                return false;
            }

            List<TerrainSorcererStreet> ListVacantTerritory = GetVacantTerritories(Params.Map);
            if (_EmplacementType == EmplacementTypes.ChoseVacant)
            {
                TerrainSorcererStreet ChosenTerritory = SpellContext.Terrain;
                if (ChosenTerritory == null || !ListVacantTerritory.Contains(ChosenTerritory))
                {
                    return false;
                }

                PreloadContent();
                if (!IsSummonDestinationWorthAI(SpellContext, ChosenTerritory))
                {
                    Params.AIEffectPreview.TargetExcludedByAI = true;
                }

                EstimatedGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, ChosenTerritory.CalculateValue(1));
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
                return true;
            }

            if (_EmplacementType == EmplacementTypes.PlayerPosition)
            {
                TerrainSorcererStreet Destination = Params.Map.GetTerrain(SpellContext.Target.GamePiece.Position);
                if (ListVacantTerritory.Contains(Destination))
                {
                    EstimatedGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, Destination.CalculateValue(1));
                }
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
                return true;
            }
            if (_EmplacementType != EmplacementTypes.RandomVacant)
            {
                return false;
            }

            long Total = 0;
            foreach (TerrainSorcererStreet VacantTerritory in ListVacantTerritory)
            {
                Total += VacantTerritory.CalculateValue(1);
            }
            if (ListVacantTerritory.Count != 0)
            {
                EstimatedGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, Total / ListVacantTerritory.Count);
            }
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            Player Owner;
            if (TargetSpellContext != null)
            {
                Owner = TargetSpellContext.Target;
            }
            else
            {
                Owner = LocalContext.SelfCreature.Owner;
            }

            TerrainSorcererStreet TargetTerritory;
            if (_EmplacementType == EmplacementTypes.ChoseVacant)
            {
                TargetTerritory = LocalContext.SpellContext.Terrain;
            }
            else if (_EmplacementType == EmplacementTypes.RandomVacant)
            {
                List<TerrainSorcererStreet> ListVacantTerritory = GetVacantTerritories(Params.Map);
                if (ListVacantTerritory.Count == 0)
                {
                    return null;
                }
                TargetTerritory = ListVacantTerritory[RandomHelper.Next(ListVacantTerritory.Count)];
            }
            else
            {
                TargetTerritory = LocalContext.PreviousTerrain;
                if (_EmplacementType == EmplacementTypes.PlayerPosition)
                {
                    TargetTerritory = Params.Map.GetTerrain(Owner.GamePiece.Position);
                }
                if (!GetVacantTerritories(Params.Map).Contains(TargetTerritory))
                {
                    return null;
                }
            }
            string CreatureName = _CreatureName;
            if (_CreatureName == "Random")
            {
                string CreatureFolder = "Content/Sorcerer Street/Creature Cards/";
                string[] ArrayCreatureFile = Directory.GetFiles(CreatureFolder, "*.pec", SearchOption.AllDirectories);
                string SelectedCreature = ArrayCreatureFile[RandomHelper.Next(ArrayCreatureFile.Length)];
                SelectedCreature = SelectedCreature.Remove(SelectedCreature.Length - 4, 4).Remove(0, CreatureFolder.Length);
                CreatureName = SelectedCreature;
            }
            CreatureCard Creature;
            if (_SummonType == SummonTypes.Clone)
            {
                CreatureCard Original = LocalContext.SelfCreature.Creature;
                Creature = (CreatureCard)Original.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                Creature.CurrentHP = Original.CurrentHP;
                Creature.MaxHP = Original.MaxHP;
                Creature.CurrentST = Original.CurrentST;
            }
            else
            {
                if (_CreatureName != "Random")
                {
                    PreloadContent();
                    Creature = (CreatureCard)CreatureTemplate.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                }
                else
                {
                    Creature = new CreatureCard(CreatureName, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                }
                Creature.ClearAbilities();
            }
            Params.Map.PlaceSpellCreature(TargetTerritory, Owner, Creature, true);
            return "Summon " + Creature.Name;
        }

        protected override BaseEffect DoCopy()
        {
            SummonCreatureEffect NewEffect = new SummonCreatureEffect(Params);

            NewEffect._CreatureName = _CreatureName;
            NewEffect._EmplacementType = _EmplacementType;
            NewEffect._SummonType = _SummonType;
            NewEffect.CreatureTemplate = CreatureTemplate;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SummonCreatureEffect NewEffect = (SummonCreatureEffect)Copy;

            _CreatureName = NewEffect._CreatureName;
            _EmplacementType = NewEffect._EmplacementType;
            _SummonType = NewEffect._SummonType;
            CreatureTemplate = NewEffect.CreatureTemplate;
        }

        #region Properties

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
                CreatureTemplate = null;
            }
        }

        [CategoryAttribute(""),
        DescriptionAttribute("Summon at the player, a random vacant territory, the confirmed destination, or the territory just vacated by movement."),
        DefaultValueAttribute(EmplacementTypes.PlayerPosition)]
        public EmplacementTypes EmplacementType
        {
            get
            {
                return _EmplacementType;
            }
            set
            {
                _EmplacementType = value;
            }
        }

        [CategoryAttribute(""),
        DescriptionAttribute("The Target."),
        DefaultValueAttribute(0)]
        public SummonTypes SummonType
        {
            get
            {
                return _SummonType;
            }
            set
            {
                _SummonType = value;
                CreatureTemplate = null;
            }
        }

        #endregion
    }
}
