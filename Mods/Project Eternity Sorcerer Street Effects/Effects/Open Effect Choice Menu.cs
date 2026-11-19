using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class OpenEffectChoiceMenu : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Choose Effect";

        private List<Option> _ListOption;

        private sealed class EffectChoice : ActionPanelSpellChoice
        {
            private readonly OpenEffectChoiceMenu Effect;
            private readonly SpellActivationContext SpellTargets;
            private readonly List<Option> ListEffectChoice;
            private bool AlreadyChose;

            public EffectChoice(SorcererStreetMap Map, OpenEffectChoiceMenu Effect, SpellActivationContext SpellTargets)
                : base(Map, SpellTargets.SpellUser, "Choose an effect", Effect.ListOption.Count, false)
            {
                this.Effect = Effect;
                this.SpellTargets = SpellTargets;
                ListEffectChoice = new List<Option>(Effect.ListOption);
            }

            protected override void Choose(int ChoiceIndex)
            {
                if (AlreadyChose)
                {
                    return;
                }

                AlreadyChose = true;
                Effect.Apply(SpellTargets, ListEffectChoice[ChoiceIndex]);
            }

            protected override string GetChoiceLabel(int ChoiceIndex)
            {
                return ListEffectChoice[ChoiceIndex].Label;
            }
        }

        public enum Scopes { SpellUser, OwnedCreatures, AllCreatures }
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public sealed class Option
        {
            private string _Label = "";
            private Scopes _Scope;
            private int _Turns;
            private List<BaseEffect> _ListEffect;

            public Option()
            {
                _ListEffect = new List<BaseEffect>();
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
            [Description("The creatures this choice can affect.")]
            [DefaultValue(Scopes.SpellUser)]
            public Scopes Scope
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

        public OpenEffectChoiceMenu()
            : base(Name, false)
        {
            _ListOption = new List<Option>();
        }

        public OpenEffectChoiceMenu(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ListOption = new List<Option>();
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override void Load(BinaryReader BR)
        {
            int OptionCount = BR.ReadInt32();

            ListOption.Clear();
            for (int OptionIndex = 0; OptionIndex < OptionCount; OptionIndex++)
            {
                Option EffectChoice = new Option { Label = BR.ReadString(), Scope = (Scopes)BR.ReadByte(), Turns = BR.ReadInt32() };
                int EffectCount = BR.ReadInt32();

                for (int EffectIndex = 0; EffectIndex < EffectCount; EffectIndex++)
                {
                    EffectChoice.ListEffect.Add(BaseEffect.FromFile(BR, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget));
                }

                ListOption.Add(EffectChoice);
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(ListOption.Count);
            foreach (Option EffectChoice in ListOption)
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

        protected override string DoExecuteEffect()
        {
            SorcererStreetMap Map = Params.Map;
            if (Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return null;
            }

            SpellActivationContext SpellTargets = LocalContext.RequireSelection();
            Params.QueueSpellEffectChoice(new EffectChoice(Map, this, SpellTargets));
            return "Choose an effect";
        }

        private void Apply(SpellActivationContext SpellTargets, Option Option)
        {
            SorcererStreetMap Map = Params.Map;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Params.GlobalContext);
            try
            {
                ManualSkill Spell = new ManualSkill(Option.Label)
                {
                    Target = new SorcererStreetCardSpellTarget(Params),
                    ListRequirement = new List<BaseSkillRequirement>(),
                    ListEffect = CopyEffects(Option.ListEffect)
                };
                if (Option.Turns > 0)
                {
                    foreach (BaseEffect ActiveEffect in Spell.ListEffect)
                    {
                        ActiveEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns + Map.ListPlayer.IndexOf(SpellTargets.SpellUser);
                        ActiveEffect.Lifetime[0].LifetimeTypeValue = Option.Turns;
                        ActiveEffect.Lifetime[0].Lifetime = Option.Turns;
                    }
                    SpellTargets.SpellUser.Enchant = EnchantHelper.CreatePassiveEnchant(Option.Label, Spell.ListEffect);
                    EnchantHelper.ReapplyPlayerEnchant(Map, SpellTargets.SpellUser);
                }
                else if (Option.Scope == Scopes.SpellUser)
                {
                    Params.GlobalContext.SetMapEffectTarget(Map, null, Map.ListPlayer.IndexOf(SpellTargets.SpellUser), null, null, Map.ListPlayer.IndexOf(SpellTargets.SpellUser));
                    Params.GlobalContext.Selection = SpellTargets;

                    for (int E = Spell.ListEffect.Count - 1; E >= 0; E--)
                    {
                        Spell.ListEffect[E].ExecuteEffect();
                    }
                }
                else
                {
                    List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
                    foreach (TerrainSorcererStreet ActiveTerritory in Map.ListSummonedCreature)
                    {
                        if (Option.Scope == Scopes.AllCreatures || ActiveTerritory.PlayerOwner == SpellTargets.SpellUser)
                        {
                            ListTargetTerritory.Add(ActiveTerritory);
                        }
                    }
                    foreach (TerrainSorcererStreet ActiveTargetTerritory in ListTargetTerritory)
                    {
                        EnchantHelper.ActivateEnchantOnCreature(Map, Params.GlobalContext, Spell, Map.ListPlayer.IndexOf(ActiveTargetTerritory.PlayerOwner), ActiveTargetTerritory.DefendingCreature, SpellTargets);
                    }
                }

                Map.UpdateTotalMagic();
            }
            finally
            {
                Params.GlobalContext.RestoreActivation(PreviousContext);
            }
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
            ListOption = new List<Option>(Source.ListOption.Count);
            foreach (Option SourceChoice in Source.ListOption)
            {
                ListOption.Add(new Option
                {
                    Label = SourceChoice.Label,
                    Scope = SourceChoice.Scope,
                    Turns = SourceChoice.Turns,
                    ListEffect = CopyEffects(SourceChoice.ListEffect)
                });
            }
        }

        private static List<BaseEffect> CopyEffects(List<BaseEffect> ListEffect)
        {
            List<BaseEffect> ListCopiedEffect = new List<BaseEffect>(ListEffect.Count);
            foreach (BaseEffect Effect in ListEffect)
            {
                ListCopiedEffect.Add(Effect.Copy());
            }
            return ListCopiedEffect;
        }

        #region Properties

        [Category("Effects"),
        Description("Choices supported in local games only; network choice synchronization is not implemented.")]
        public List<Option> ListOption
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
