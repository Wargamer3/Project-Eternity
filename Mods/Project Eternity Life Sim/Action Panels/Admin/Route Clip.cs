using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Cuts road routes where they cross a circle's edge, keeping the parts inside it or the parts outside it.
    static class RouteClip
    {
        public static void Clip(IList<Vector2[]> ListRoutes, Vector2 Center, float Radius, bool KeepInside, List<Vector2[]> ListResult)
        {
            List<Vector2> ListPart = new List<Vector2>();
            foreach (Vector2[] Route in ListRoutes)
            {
                ListPart.Clear();
                for (int P = 0; P + 1 < Route.Length; P++)
                {
                    Vector2 From = Route[P];
                    Vector2 To = Route[P + 1];
                    float Enter;
                    float Exit;
                    bool Crosses = GetInsideSpan(From, To, Center, Radius, out Enter, out Exit);
                    if (KeepInside)
                    {
                        if (!Crosses)
                        {
                            Flush(ListPart, ListResult);
                            continue;
                        }
                        AddPoint(ListPart, Vector2.Lerp(From, To, Enter));
                        AddPoint(ListPart, Vector2.Lerp(From, To, Exit));
                        if (Exit < 1f)
                        {
                            Flush(ListPart, ListResult);
                        }
                        continue;
                    }

                    if (!Crosses)
                    {
                        AddPoint(ListPart, From);
                        AddPoint(ListPart, To);
                        continue;
                    }
                    if (Enter > 0f)
                    {
                        AddPoint(ListPart, From);
                        AddPoint(ListPart, Vector2.Lerp(From, To, Enter));
                    }
                    Flush(ListPart, ListResult);
                    if (Exit < 1f)
                    {
                        AddPoint(ListPart, Vector2.Lerp(From, To, Exit));
                        AddPoint(ListPart, To);
                    }
                }
                Flush(ListPart, ListResult);
            }
        }

        // The part of the segment inside the circle, as fractions of the segment. Returns false when no part of it is inside.
        static bool GetInsideSpan(Vector2 From, Vector2 To, Vector2 Center, float Radius, out float Enter, out float Exit)
        {
            Enter = 0f;
            Exit = 1f;
            Vector2 Along = To - From;
            Vector2 Offset = From - Center;
            float A = Vector2.Dot(Along, Along);
            float C = Vector2.Dot(Offset, Offset) - Radius * Radius;
            if (A < .0001f)
            {
                return C <= 0f;
            }

            float B = 2f * Vector2.Dot(Offset, Along);
            float Discriminant = B * B - 4f * A * C;
            if (Discriminant <= 0f)
            {
                return false;
            }
            float Root = MathF.Sqrt(Discriminant);
            Enter = Math.Max(0f, (-B - Root) / (2f * A));
            Exit = Math.Min(1f, (-B + Root) / (2f * A));
            return Enter < Exit;
        }

        static void AddPoint(List<Vector2> ListPart, Vector2 Point)
        {
            if (ListPart.Count > 0 && Vector2.DistanceSquared(ListPart[ListPart.Count - 1], Point) < .01f)
            {
                return;
            }
            ListPart.Add(Point);
        }

        static void Flush(List<Vector2> ListPart, List<Vector2[]> ListResult)
        {
            if (ListPart.Count >= 2)
            {
                ListResult.Add(ListPart.ToArray());
            }
            ListPart.Clear();
        }
    }
}
