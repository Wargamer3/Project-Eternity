using System;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class EffectChoiceOption
    {
        private string _Label = "";
        private OpenEffectChoiceMenu.Scopes _Scope;
        private int _Turns;
        private List<BaseEffect> _ListEffect;

        public EffectChoiceOption()
        {
            _ListEffect = new List<BaseEffect>();
        }

        public static int GetBestOptionIndexAI(SorcererStreetBattleParams Params, List<EffectChoiceOption> ListOption, SpellActivationContext SpellContext, out long BestOptionGoldValue)
        {
            int BestOptionIndex = 0;
            BestOptionGoldValue = long.MinValue;
            for (int O = 0; O < ListOption.Count; O++)
            {
                long OptionGoldValue = ListOption[O].GetGoldValueForAI(Params, SpellContext);
                if (OptionGoldValue > BestOptionGoldValue)
                {
                    BestOptionGoldValue = OptionGoldValue;
                    BestOptionIndex = O;
                }
            }

            return BestOptionIndex;
        }

        private long GetGoldValueForAI(SorcererStreetBattleParams Params, SpellActivationContext SpellContext)
        {
            SpellActivationContext OptionSpellContext = new SpellActivationContext(SpellContext);
            if (_Turns > 0)
            {
                OptionSpellContext.SpellType = SpellCard.SpellTypes.SingleEnchant;
            }

            ManualSkill OptionSkill = new ManualSkill(_Label)
            {
                Target = CreateTargetForAI(Params),
                ListRequirement = new List<BaseSkillRequirement>(),
                ListEffect = _ListEffect
            };
            AISpellForecast OptionForecast = new AISpellForecast(Params.Map, SpellContext.SpellUser, 0);
            long OptionGoldValue = OptionForecast.GetSkillValueForAI(OptionSkill, OptionSpellContext, out _);
            if (_Turns > 0)
            {
                return OptionGoldValue * _Turns;
            }

            if (_Scope == OpenEffectChoiceMenu.Scopes.OwnedCreaturesInRandomArea)
            {
                return OptionGoldValue / Math.Max(1, Params.Map.ListArea.Count);
            }

            return OptionGoldValue;
        }

        private ManualSkillTarget CreateTargetForAI(SorcererStreetBattleParams Params)
        {
            if (_Turns > 0 || _Scope == OpenEffectChoiceMenu.Scopes.SpellUser)
            {
                SorcererStreetPlayerTargetType SpellUserTarget = new SorcererStreetPlayerTargetType(Params);
                SpellUserTarget.PlayerTarget = SorcererStreetPlayerTargetType.PlayerTargets.Self;
                return SpellUserTarget;
            }

            if (_Scope == OpenEffectChoiceMenu.Scopes.AllPlayers)
            {
                return new SorcererStreetAllPlayerTargetType(Params);
            }

            SorcererStreetAllCreaturesTargetType CreatureTarget = new SorcererStreetAllCreaturesTargetType(Params);
            if (_Scope == OpenEffectChoiceMenu.Scopes.OwnedCreatures || _Scope == OpenEffectChoiceMenu.Scopes.OwnedCreaturesInRandomArea)
            {
                CreatureTarget.CreatureType = SorcererStreetAllCreaturesTargetType.CreatureTypes.Own;
            }

            return CreatureTarget;
        }

        public override string ToString()
        {
            return Label;
        }

        #region Properties

        [Category("Effects")]
        [Description("The text shown for this choice.")]
        [DefaultValue("")]
        public string Label
        {
            get
            {
                return _Label;
            }
            set
            {
                _Label = value;
            }
        }

        [Category("Effects")]
        [Description("The players or creatures this choice affects.")]
        [DefaultValue(OpenEffectChoiceMenu.Scopes.SpellUser)]
        public OpenEffectChoiceMenu.Scopes Scope
        {
            get
            {
                return _Scope;
            }
            set
            {
                _Scope = value;
            }
        }

        [Category("Effects")]
        [Description("The number of turns the chosen effect lasts.")]
        [DefaultValue(0)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        [Category("Effects")]
        [Description("The effects applied when this option is chosen.")]
        public List<BaseEffect> ListEffect
        {
            get
            {
                return _ListEffect;
            }
            set
            {
                _ListEffect = value;
            }
        }

        #endregion
    }
}
