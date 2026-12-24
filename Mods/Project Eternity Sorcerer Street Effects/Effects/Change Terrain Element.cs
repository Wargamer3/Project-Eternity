using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeTerrainElementEffect : SorcererStreetEffect
    {
        public enum TerrainChoices { Fixed, OwnerMostNumerous }

        public static string Name = "Sorcerer Street Change Terrain Element";

        private TerrainChoices _TerrainChoice;
        private string _TerrainType;

        public ChangeTerrainElementEffect()
            : base(Name, false)
        {
            _TerrainChoice = TerrainChoices.Fixed;
            _TerrainType = TerrainSorcererStreet.NeutralElement;
        }

        public ChangeTerrainElementEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _TerrainChoice = TerrainChoices.Fixed;
            _TerrainType = TerrainSorcererStreet.NeutralElement;
        }

        public static List<string> GetMostNumerousTerrainTypes(SorcererStreetMap Map, TerrainSorcererStreet TargetTerritory)
        {
            string[] ArrayEligibleTerrainType =
            {
                TerrainSorcererStreet.EarthElement,
                TerrainSorcererStreet.WaterElement,
                TerrainSorcererStreet.FireElement,
                TerrainSorcererStreet.AirElement,
                TerrainSorcererStreet.NeutralElement,
                TerrainSorcererStreet.MultiElement
            };

            List<string> ListMostNumerousTerrainType = new List<string>();
            if (TargetTerritory == null || TargetTerritory.PlayerOwner == null)
            {
                return ListMostNumerousTerrainType;
            }

            int[] ArrayOwnedTerrainCount = new int[ArrayEligibleTerrainType.Length];
            int HighestOwnedTerrainCount = 0;
            foreach (TerrainSorcererStreet OwnedTerritory in TargetTerritory.PlayerOwner.ListSummonedCreature)
            {
                int TerrainTypeIndex = Array.IndexOf(ArrayEligibleTerrainType, Map.TerrainHolder.ListTerrainType[OwnedTerritory.TerrainTypeIndex]);
                if (TerrainTypeIndex >= 0)
                {
                    ArrayOwnedTerrainCount[TerrainTypeIndex]++;
                    HighestOwnedTerrainCount = Math.Max(HighestOwnedTerrainCount, ArrayOwnedTerrainCount[TerrainTypeIndex]);
                }
            }

            if (HighestOwnedTerrainCount == 0)
            {
                return ListMostNumerousTerrainType;
            }

            for (int T = 0; T < ArrayEligibleTerrainType.Length; T++)
            {
                if (ArrayOwnedTerrainCount[T] == HighestOwnedTerrainCount)
                {
                    ListMostNumerousTerrainType.Add(ArrayEligibleTerrainType[T]);
                }
            }

            return ListMostNumerousTerrainType;
        }

        protected override void Load(BinaryReader BR)
        {
            _TerrainChoice = (TerrainChoices)BR.ReadByte();
            _TerrainType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_TerrainChoice);
            BW.Write(_TerrainType);
        }

        public override bool CanActivate()
        {
            if (_TerrainChoice == TerrainChoices.OwnerMostNumerous)
            {
                return GetMostNumerousTerrainTypes(Params.Map, Params.GlobalSpellContext.Terrain).Count > 0;
            }

            return true;
        }

        public override void MakeChoiceBeforeSpellAnimation()
        {
            if (_TerrainChoice == TerrainChoices.OwnerMostNumerous)
            {
                SpellActivationContext SpellContext = Params.GlobalSpellContext;
                List<string> ListTerrainType = GetMostNumerousTerrainTypes(Params.Map, SpellContext.Terrain);
                SpellContext.TerrainType = ListTerrainType[ProjectEternity.Core.RandomHelper.Next(ListTerrainType.Count)];
            }
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            if (ExpectedCreatureState.Territory.IsElementProtected(Params.Map.GetGlobalCreatureAbilities()))
            {
                return true;
            }

            if (_TerrainChoice == TerrainChoices.OwnerMostNumerous)
            {
                ExpectedCreatureState.ListPossibleLandElement = GetMostNumerousTerrainTypes(Params.Map, ExpectedCreatureState.Territory);
            }
            else
            {
                ExpectedCreatureState.LandElement = _TerrainType;
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Enchant
                && LocalContext.ActiveTerrain.IsElementProtected(Params.GlobalContext.GetGlobalAbilities()))
            {
                return "Land element change prevented";
            }

            TerrainSorcererStreet TargetTerritory = LocalContext.ActiveTerrain;
            string NewTerrainType = _TerrainType;
            if (_TerrainChoice == TerrainChoices.OwnerMostNumerous)
            {
                NewTerrainType = LocalContext.SpellContext.TerrainType;
                if (!GetMostNumerousTerrainTypes(Params.Map, TargetTerritory).Contains(NewTerrainType))
                {
                    return null;
                }
            }

            if (Params.Map != null)
            {
                ActionPanelTerrainChange.ChangeTerrainElement(Params.Map, TargetTerritory, NewTerrainType);
            }

            return "Terrain element changed to " + NewTerrainType;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeTerrainElementEffect NewEffect = new ChangeTerrainElementEffect(Params);

            NewEffect._TerrainChoice = _TerrainChoice;
            NewEffect._TerrainType = _TerrainType;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeTerrainElementEffect NewEffect = (ChangeTerrainElementEffect)Copy;

            _TerrainChoice = NewEffect._TerrainChoice;
            _TerrainType = NewEffect._TerrainType;
        }

        #region Properties

        [Category("Effects")]
        [Description("Fixed gives the land the Terrain Type below. Owner Most Numerous gives it the land type the owner holds most, chosen at random on a tie.")]
        [DefaultValue(TerrainChoices.Fixed)]
        public TerrainChoices TerrainChoice
        {
            get
            {
                return _TerrainChoice;
            }
            set
            {
                _TerrainChoice = value;
            }
        }

        [Category("Effects")]
        [Description("The terrain type given to the land when Terrain Choice is Fixed: Neutral, Fire, Water, Earth, Air or Multi-Element.")]
        [DefaultValue(TerrainSorcererStreet.NeutralElement)]
        public string TerrainType
        {
            get
            {
                return _TerrainType;
            }
            set
            {
                _TerrainType = value;
            }
        }

        #endregion
    }
}
