using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class CharacterCapability
    {
        public readonly string RelativePath;
        public string Name;
        public string Description;

        public List<Trait> ListTraits;
        public List<string> ListTraitsRelativePath;

        public byte ActionCost;
        public List<ActionEffect> ListActionEffect;

        public Texture2D sprIcon;
        public bool IsLocked;
        public byte LockedLevel;
        public bool IsVisible;
        // The item whose capability it is, such as a scroll that casts its spell. Null for a capability of the character.
        public Item SourceItem;
        // The spell of the item the capability casts, such as the spell of a scroll or one spell of a staff's list, and the rank the item casts it at.
        // Null for a capability that casts none.
        public Spell SourceItemSpell;
        public int SourceItemSpellRank;

        public CharacterCapability()
        {
            RelativePath = string.Empty;
            Name = string.Empty;
            Description = string.Empty;
            ListTraits = new List<Trait>();
            ListTraitsRelativePath = new List<string>();
            ListActionEffect = new List<ActionEffect>();
        }

        public CharacterCapability(string FilePath, ContentManager Content)
        {
            RelativePath = FilePath;
            FileStream FS = new FileStream("Content/Life Sim/Capabilities/" + FilePath + ".pecap", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();

            byte ListTraitsCount = BR.ReadByte();
            ListTraits = new List<Trait>(ListTraitsCount);
            ListTraitsRelativePath = new List<string>(ListTraitsCount);
            for (int T = 0; T < ListTraitsCount; ++T)
            {
                ListTraitsRelativePath.Add(BR.ReadString());
            }

            ActionCost = BR.ReadByte();
            byte ListActionCount = BR.ReadByte();
            ListActionEffect = new List<ActionEffect>(ListActionCount);

            for (int A = 0; A < ListActionCount; ++A)
            {
                string ActionPath = BR.ReadString();

                ListActionEffect.Add(LifeSimCharacterParams.DicActionEffect[ActionPath].LoadCopy(BR));
            }

            BR.Close();
            FS.Close();
        }

        public void Init(LifeSimCharacterParams Params)
        {
            foreach (ActionEffect ActiveEffect in ListActionEffect)
            {
                ActiveEffect.Init(Params);
            }
        }

        public bool ActivateFromMenu()
        {
            if (ListActionEffect == null || ListActionEffect.Count == 0)
            {
                return false;
            }

            ListActionEffect[0].ActivateFromMenu(this);
            return true;
        }

        /// <summary>
        /// True when the capability has the trait at this path under Life Sim/Traits.
        /// </summary>
        public bool HasTraitAsset(string RelativePath)
        {
            foreach (string ActiveTraitPath in ListTraitsRelativePath)
            {
                if (string.Equals(ActiveTraitPath.Replace('\\', '/'), RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
