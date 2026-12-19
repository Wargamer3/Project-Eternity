using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    static class Simplex
    {
        static readonly int[] Perm;

        static Simplex()
        {
            Perm = new int[512];
            int[] ArraySource = new int[] { 151, 160, 137, 91, 90, 15, 131, 13, 201, 95, 96, 53, 194, 233, 7, 225, 140, 36, 103, 30, 69, 142, 8, 99, 37, 240, 21, 10, 23, 190, 6, 148, 247, 120, 234, 75, 0, 26, 197, 62, 94, 252, 219, 203, 117, 35, 11, 32, 57, 177, 33, 88, 237, 149, 56, 87, 174,
                20, 125, 136, 171, 168, 68, 175, 74, 165, 71, 134, 139, 48, 27, 166, 77, 146, 158, 231, 83, 111, 229, 122, 60, 211, 133, 230, 220, 105, 92, 41, 55, 46, 245, 40, 244, 102, 143, 54, 65, 25, 63, 161, 1, 216, 80, 73, 209, 76, 132, 187, 208, 89, 18, 169, 200, 196, 135, 130, 116,
                188, 159, 86, 164, 100, 109, 198, 173, 186, 3, 64, 52, 217, 226, 250, 124, 123, 5, 202, 38, 147, 118, 126, 255, 82, 85, 212, 207, 206, 59, 227, 47, 16, 58, 17, 182, 189, 28, 42, 223, 183, 170, 213, 119, 248, 152, 2, 44, 154, 163, 70, 221, 153, 101, 155, 167, 43, 172, 9, 129,
                22, 39, 253, 19, 98, 108, 110, 79, 113, 224, 232, 178, 185, 112, 104, 218, 246, 97, 228, 251, 34, 242, 193, 238, 210, 144, 12, 191, 179, 162, 241, 81, 51, 145, 235, 249, 14, 239, 107, 49, 192, 214, 31, 181, 199, 106, 157, 184, 84, 204, 176, 115, 121, 50, 45, 127, 4, 150, 254,
                138, 236, 205, 93, 222, 114, 67, 29, 24, 72, 243, 141, 128, 195, 78, 66, 215, 61, 156, 180 };
            for (int P = 0; P < 256; P++)
            {
                Perm[P] = ArraySource[P];
                Perm[P + 256] = ArraySource[P];
            }
        }

        public static float Noise(float X, float Y)
        {
            float S = (X + Y) * 0.3660254f;
            int I = (int)Math.Floor(X + S);
            int J = (int)Math.Floor(Y + S);
            float T = (I + J) * 0.2113248f;
            float X0 = X - (I - T);
            float Y0 = Y - (J - T);
            int I1;
            if (X0 > Y0)
            {
                I1 = 1;
            }
            else
            {
                I1 = 0;
            }
            int J1;
            if (X0 > Y0)
            {
                J1 = 0;
            }
            else
            {
                J1 = 1;
            }
            float X1 = X0 - I1 + 0.2113248f;
            float Y1 = Y0 - J1 + 0.2113248f;
            float X2 = X0 - 1f + 0.4226497f;
            float Y2 = Y0 - 1f + 0.4226497f;
            int II = I & 255;
            int JJ = J & 255;
            float N0 = Corner(Perm[II + Perm[JJ]], X0, Y0);
            float N1 = Corner(Perm[II + I1 + Perm[JJ + J1]], X1, Y1);
            float N2 = Corner(Perm[II + 1 + Perm[JJ + 1]], X2, Y2);
            return 70f * (N0 + N1 + N2);
        }

        static float Corner(int Hash, float X, float Y)
        {
            float T = 0.5f - X * X - Y * Y;
            if (T < 0f)
            {
                return 0f;
            }

            T *= T;
            int H = Hash & 7;
            float U;
            if (H < 4)
            {
                U = X;
            }
            else
            {
                U = Y;
            }
            float V;
            if (H < 4)
            {
                V = Y;
            }
            else
            {
                V = X;
            }
            float U2;

            if ((H & 1) == 0)
            {
                U2 = U;
            }
            else
            {
                U2 = -U;
            }

            float V2;

            if ((H & 2) == 0)
            {
                V2 = V;
            }
            else
            {
                V2 = -V;
            }

            return T * T * ((U2) + (V2));
        }
    }

}
