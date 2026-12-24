using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class OpenEffectChoiceMenu : SorcererStreetEffect
    {
        public enum Scopes { SpellUser, OwnedCreatures, AllCreatures, OwnedCreaturesInRandomArea, AllPlayers }

        public static string Name = "Sorcerer Street Choose Effect";

        private List<EffectChoiceOption> _ListOption;

        private sealed class EffectChoice : ActionPanelSpellChoice
        {
            private readonly SorcererStreetBattleParams Params;
            private readonly SpellActivationContext TargetSpellContext;
            private readonly List<EffectChoiceOption> ListEffectChoice;
            private bool AlreadyChose;
            private int AIChoiceIndex;

            public EffectChoice(SorcererStreetMap Map, SorcererStreetBattleParams Params, List<EffectChoiceOption> ListOption, SpellActivationContext TargetSpellContext)
                : base(Map, TargetSpellContext.SpellUser, "Choose an effect", ListOption.Count, false)
            {
                this.Params = Params;
                this.TargetSpellContext = TargetSpellContext;
                ListEffectChoice = new List<EffectChoiceOption>(ListOption);
            }

            public override void OnSelect()
            {
                if (TargetSpellContext.SpellUser.IsAIControlled())
                {
                    AIChoiceIndex = EffectChoiceOption.GetBestOptionIndexAI(Params, ListEffectChoice, TargetSpellContext, out _);
                }
            }

            protected override int GetPreferredChoiceIndex()
            {
                return AIChoiceIndex;
            }

            protected override void Choose(int ChoiceIndex)
            {
                if (AlreadyChose)
                {
                    return;
                }

                AlreadyChose = true;
                Apply(ListEffectChoice[ChoiceIndex]);
            }

            private void Apply(EffectChoiceOption ChosenOption)
            {
                SorcererStreetPlayerContext PlayerContext = Params.GlobalPlayerContext;
                int SpellUserIndex = Map.ListPlayer.IndexOf(TargetSpellContext.SpellUser);
                PlayerContext.SetPlayer(SpellUserIndex, TargetSpellContext.SpellUser);
                Params.GlobalSpellContext = TargetSpellContext;
                List<BaseEffect> ListChosenEffect = new List<BaseEffect>(ChosenOption.ListEffect.Count);
                foreach (BaseEffect SourceEffect in ChosenOption.ListEffect)
                {
                    ListChosenEffect.Add(SourceEffect.Copy());
                }

                ManualSkill Spell = new ManualSkill(ChosenOption.Label)
                {
                    Target = new SorcererStreetCardSpellTarget(Params),
                    ListRequirement = new List<BaseSkillRequirement>(),
                    ListEffect = ListChosenEffect
                };
                if (ChosenOption.Turns > 0)
                {
                    foreach (BaseEffect ActiveEffect in Spell.ListEffect)
                    {
                        ActiveEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns + SpellUserIndex;
                        ActiveEffect.Lifetime[0].LifetimeTypeValue = ChosenOption.Turns;
                        ActiveEffect.Lifetime[0].Lifetime = ChosenOption.Turns;
                    }
                    TargetSpellContext.SpellUser.Enchant = EnchantHelper.CreatePassiveEnchant(ChosenOption.Label, Spell.ListEffect);
                    EnchantHelper.ReapplyPlayerEnchant(Map, TargetSpellContext.SpellUser);
                }
                else if (ChosenOption.Scope == Scopes.SpellUser)
                {
                    EnchantHelper.ActivateOnPlayer(Map, Params.GlobalContext, Spell, SpellUserIndex, null, TargetSpellContext);
                }
                else if (ChosenOption.Scope == Scopes.AllPlayers)
                {
                    foreach (int PlayerIndex in Map.GetOccupiedPlayerIndexes())
                    {
                        Player AffectedPlayer = Map.ListPlayer[PlayerIndex];
                        if (AffectedPlayer.TeamIndex >= 0)
                        {
                            SpellActivationContext PlayerSpellContext = new SpellActivationContext(TargetSpellContext);
                            PlayerSpellContext.Target = AffectedPlayer;
                            EnchantHelper.ActivateOnPlayer(Map, Params.GlobalContext, Spell, PlayerIndex, null, PlayerSpellContext);
                        }
                    }
                }
                else
                {
                    List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
                    foreach (TerrainSorcererStreet ActiveTerritory in Map.ListSummonedCreature)
                    {
                        if (ChosenOption.Scope == Scopes.AllCreatures || ActiveTerritory.PlayerOwner == TargetSpellContext.SpellUser)
                        {
                            ListTargetTerritory.Add(ActiveTerritory);
                        }
                    }
                    if (ChosenOption.Scope == Scopes.OwnedCreaturesInRandomArea && ListTargetTerritory.Count > 0)
                    {
                        Area ChosenArea = Map.GetTerrainArea(ListTargetTerritory[RandomHelper.Next(ListTargetTerritory.Count)]);
                        for (int T = ListTargetTerritory.Count - 1; T >= 0; T--)
                        {
                            if (Map.GetTerrainArea(ListTargetTerritory[T]) != ChosenArea)
                            {
                                ListTargetTerritory.RemoveAt(T);
                            }
                        }
                    }

                    foreach (TerrainSorcererStreet ActiveTargetTerritory in ListTargetTerritory)
                    {
                        EnchantHelper.ActivateEnchantOnCreature(Map, Params.GlobalContext, Spell, Map.ListPlayer.IndexOf(ActiveTargetTerritory.PlayerOwner), ActiveTargetTerritory.DefendingCreature, TargetSpellContext);
                    }
                }

                Map.UpdateTotalMagic();
            }

            protected override string GetChoiceLabel(int ChoiceIndex)
            {
                return ListEffectChoice[ChoiceIndex].Label;
            }
        }

        public OpenEffectChoiceMenu()
            : base(Name, false)
        {
            _ListOption = new List<EffectChoiceOption>();
        }

        public OpenEffectChoiceMenu(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ListOption = new List<EffectChoiceOption>();
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null)
            {
                return false;
            }

            EffectChoiceOption.GetBestOptionIndexAI(Params, ListOption, Preview.SpellContext, out long BestOptionGoldValue);
            Preview.ResourceEstimates.AddBoardGoldEstimate(BestOptionGoldValue);
            return true;
        }

        protected override void Load(BinaryReader BR)
        {
            int OptionCount = BR.ReadInt32();

            ListOption.Clear();
            for (int O = 0; O < OptionCount; O++)
            {
                EffectChoiceOption EffectChoice = new EffectChoiceOption { Label = BR.ReadString(), Scope = (Scopes)BR.ReadByte(), Turns = BR.ReadInt32() };
                int EffectCount = BR.ReadInt32();

                for (int E = 0; E < EffectCount; E++)
                {
                    EffectChoice.ListEffect.Add(BaseEffect.FromFile(BR, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget));
                }

                ListOption.Add(EffectChoice);
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(ListOption.Count);
            foreach (EffectChoiceOption EffectChoice in ListOption)
            {
                BW.Write(EffectChoice.Label);
                BW.Write((byte)EffectChoice.Scope);
                BW.Write(EffectChoice.Turns);

                BW.Write(EffectChoice.ListEffect.Count);
                foreach (BaseEffect ActiveEffect in EffectChoice.ListEffect)
                {
                    ActiveEffect.WriteEffect(BW);
                }
            }
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            if (Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return null;
            }

            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TargetSpellContext.FollowUp.AddEffectChoice(new EffectChoice(Map, Params, ListOption, TargetSpellContext));
            return "Choose an effect";
        }

        protected override BaseEffect DoCopy()
        {
            OpenEffectChoiceMenu Copy = new OpenEffectChoiceMenu(Params);
            Copy.DoCopyMembers(this);
            return Copy;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OpenEffectChoiceMenu Source = (OpenEffectChoiceMenu)Copy;
            ListOption = new List<EffectChoiceOption>(Source.ListOption.Count);
            foreach (EffectChoiceOption SourceChoice in Source.ListOption)
            {
                ListOption.Add(new EffectChoiceOption
                {
                    Label = SourceChoice.Label,
                    Scope = SourceChoice.Scope,
                    Turns = SourceChoice.Turns,
                    ListEffect = CopyEffects(SourceChoice.ListEffect)
                });
            }
        }

        private List<BaseEffect> CopyEffects(List<BaseEffect> ListEffect)
        {
            List<BaseEffect> ListCopiedEffect = new List<BaseEffect>(ListEffect.Count);
            foreach (BaseEffect SourceEffect in ListEffect)
            {
                BaseEffect CopiedEffect = Params.DicEffect[SourceEffect.EffectTypeName].Copy();
                CopiedEffect.CopyMembers(SourceEffect);
                ListCopiedEffect.Add(CopiedEffect);
            }
            return ListCopiedEffect;
        }

        #region Properties

        [Category("Effects"),
        Description("Choices supported in local games only; network choice synchronization is not implemented.")]
        public List<EffectChoiceOption> ListOption
        {
            get
            {
                return _ListOption;
            }
            set
            {
                _ListOption = value;
            }
        }

        #endregion
    }
}
