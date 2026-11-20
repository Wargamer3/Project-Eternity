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

        public CharacterCapability()
        {
            Name = string.Empty;
            Description = string.Empty;
            ListTraits = new List<Trait>();
            ListTraitsRelativePath = new List<string>();
            ListActionEffect = new List<ActionEffect>();
        }

        public CharacterCapability(string FilePath, ContentManager Content)
        {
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

        public void ActivateFromMenu()
        {
            if (ListActionEffect == null || ListActionEffect.Count == 0)
            {
                throw new InvalidOperationException("Capability \"" + Name + "\" has no player activation effect.");
            }

            ListActionEffect[0].ActivateFromMenu(this);
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
