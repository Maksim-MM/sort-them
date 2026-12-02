using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SortThem.Editor
{
    public static class CapsuleMachineBuilder
    {
        public const string Prefab = Paths.Prefabs + "/CapsuleMachine.prefab";
        const string Folder = Paths.Root + "/Art/Models/CapsuleMachine";
        const string MeshAsset = Folder + "/CapsuleMachine_Meshes.asset";
        const string PaletteAsset = Folder + "/CapsuleMachine_Palette.png";
        const string PaintAsset = Folder + "/CapsuleMachine_Paint.png";
        const int PaintW = 512, PaintH = 1024;
        const float PaintSplit = 0.77f;
        const int WearBand = 926;
        static readonly RectInt WearLong = new RectInt(8, 940, 176, 44);
        static readonly RectInt WearSquare = new RectInt(200, 940, 44, 44);
        static readonly RectInt WearRound = new RectInt(260, 940, 44, 44);

        const float W = 0.64f, D = 0.56f;
        const float BodyTop = 1.05f, PitFloor = 1.08f, GlassTop = 1.6f, Top = 1.74f;
        const float Wall = 0.03f, FunnelRise = 0.07f;
        const float BallRadius = 0.065f;
        const float HoleY = 0.42f, ControlsY = 0.82f;

        const int Red = 0, Cream = 1, Dark = 2, Metal = 3, Yellow = 4, Orange = 5, Knob = 6, Floor = 7;

        static readonly Color[] Palette =
        {
            new Color(0.84f, 0.22f, 0.10f), new Color(0.93f, 0.87f, 0.72f), new Color(0.06f, 0.06f, 0.07f), new Color(0.62f, 0.63f, 0.66f),
            new Color(0.98f, 0.76f, 0.12f), new Color(0.93f, 0.45f, 0.10f), new Color(0.72f, 0.08f, 0.08f), new Color(0.80f, 0.74f, 0.60f)
        };

        static readonly Color[] BallColors =
        {
            new Color(0.90f, 0.20f, 0.20f), new Color(0.18f, 0.45f, 0.92f), new Color(0.22f, 0.72f, 0.34f),
            new Color(0.98f, 0.80f, 0.16f), new Color(0.96f, 0.48f, 0.70f), new Color(0.58f, 0.38f, 0.90f)
        };

        class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            static Vector2 Cell(int color) => new Vector2(0.89f, (color + 0.5f) / Palette.Length);

            static Vector2 Paint(Vector3 p, Vector3 n)
            {
                if (Mathf.Abs(n.y) > 0.5f) return new Vector2(p.x + 0.375f, (p.z + 0.4f) * 0.5f);
                if (Mathf.Abs(n.x) > 0.5f) return new Vector2(p.z + 0.375f, p.y * 0.5f);
                return new Vector2(p.x + 0.375f, p.y * 0.5f);
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int color)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                for (int k = 0; k < 4; k++) { N.Add(n); Uv.Add(color == Red ? Paint(V[i + k], n) : Cell(color)); }
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
            }

            static Vector2 Tile(RectInt tile, float s, float t) =>
                new Vector2((tile.x + s * tile.width) / PaintW, (tile.y + t * tile.height) / PaintH);

            void WornQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                float first = (b - a).magnitude, second = (d - a).magnitude;
                bool turn = first < second;
                var tile = Mathf.Max(first, second) > Mathf.Min(first, second) * 2f ? WearLong : WearSquare;
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                var st = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                for (int k = 0; k < 4; k++) { N.Add(n); Uv.Add(turn ? Tile(tile, st[k].y, st[k].x) : Tile(tile, st[k].x, st[k].y)); }
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
            }

            public void WornBox(Vector3 c, Vector3 size)
            {
                var h = size * 0.5f;
                Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
                WornQuad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward);
                WornQuad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), Vector3.right);
                WornQuad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left);
                WornQuad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), Vector3.up);
                WornQuad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.down);
            }

            public void Box(Vector3 c, Vector3 size, int color)
            {
                var h = size * 0.5f;
                Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
                Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward, color);
                Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), Vector3.back, color);
                Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), Vector3.right, color);
                Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left, color);
                Quad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), Vector3.up, color);
                Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.down, color);
            }

            public void Disc(Vector3 c, float radius, float length, int color, int segments = 28)
            {
                float z0 = c.z - length * 0.5f, z1 = c.z + length * 0.5f;
                int side = V.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    var n = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    V.Add(new Vector3(c.x + n.x * radius, c.y + n.y * radius, z0)); N.Add(n); Uv.Add(Cell(color));
                    V.Add(new Vector3(c.x + n.x * radius, c.y + n.y * radius, z1)); N.Add(n); Uv.Add(Cell(color));
                }
                for (int i = 0; i < segments; i++)
                {
                    int k = side + i * 2;
                    T.Add(k); T.Add(k + 2); T.Add(k + 1); T.Add(k + 1); T.Add(k + 2); T.Add(k + 3);
                }
                int cap = V.Count;
                bool worn = color == Knob;
                V.Add(new Vector3(c.x, c.y, z1)); N.Add(Vector3.forward); Uv.Add(worn ? Tile(WearRound, 0.5f, 0.5f) : Cell(color));
                for (int i = 0; i <= segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    V.Add(new Vector3(c.x + Mathf.Cos(a) * radius, c.y + Mathf.Sin(a) * radius, z1)); N.Add(Vector3.forward);
                    Uv.Add(worn ? Tile(WearRound, 0.5f + Mathf.Cos(a) * 0.49f, 0.5f + Mathf.Sin(a) * 0.49f) : Cell(color));
                }
                for (int i = 0; i < segments; i++) { T.Add(cap); T.Add(cap + 1 + i); T.Add(cap + 2 + i); }
            }

            public void Funnel(float halfX, float halfZ, float edgeY, float centerY, int color)
            {
                var corners = new[]
                {
                    new Vector3(-halfX, edgeY, -halfZ), new Vector3(-halfX, edgeY, halfZ), new Vector3(halfX, edgeY, halfZ), new Vector3(halfX, edgeY, -halfZ)
                };
                var center = new Vector3(0f, centerY, 0f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = corners[i], b = corners[(i + 1) % 4];
                    var n = Vector3.Cross(b - a, center - a).normalized;
                    int k = V.Count;
                    V.Add(a); V.Add(b); V.Add(center);
                    for (int j = 0; j < 3; j++) { N.Add(n); Uv.Add(Cell(color)); }
                    T.Add(k); T.Add(k + 1); T.Add(k + 2);
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(V);
                mesh.SetNormals(N);
                mesh.SetUVs(0, Uv);
                mesh.SetTriangles(T, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        [MenuItem("SortThem/4d. Build Capsule Machine Prefab")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("SortThem: останови Play."); return; }
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var body = new Builder();
            float hw = W * 0.5f, hd = D * 0.5f;
            body.Box(new Vector3(0f, 0.04f, 0f), new Vector3(W - 0.03f, 0.08f, D - 0.03f), Dark);
            body.Box(new Vector3(0f, (0.08f + BodyTop) * 0.5f, 0f), new Vector3(W, BodyTop - 0.08f, D), Red);
            body.Box(new Vector3(0f, (BodyTop + PitFloor) * 0.5f, 0f), new Vector3(W + 0.02f, PitFloor - BodyTop, D + 0.02f), Cream);
            float postH = GlassTop - PitFloor, postY = (GlassTop + PitFloor) * 0.5f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    body.Box(new Vector3(sx * (hw - 0.0175f), postY, sz * (hd - 0.0175f)), new Vector3(0.035f, postH, 0.035f), Cream);
            body.Box(new Vector3(0f, GlassTop + 0.01f, 0f), new Vector3(W + 0.02f, 0.02f, D + 0.02f), Cream);
            body.Box(new Vector3(0f, (GlassTop + 0.02f + Top) * 0.5f, 0f), new Vector3(W + 0.04f, Top - GlassTop - 0.02f, D + 0.04f), Red);
            body.Box(new Vector3(0f, (GlassTop + 0.02f + Top) * 0.5f, hd + 0.022f), new Vector3(W - 0.1f, 0.085f, 0.008f), Cream);
            body.Funnel(hw - Wall, hd - Wall, PitFloor + FunnelRise, PitFloor, Floor);

            body.Box(new Vector3(0f, 0.2f, hd + 0.002f), new Vector3(W - 0.06f, 0.05f, 0.006f), Orange);
            body.Box(new Vector3(0f, 0.62f, hd + 0.002f), new Vector3(W - 0.06f, 0.02f, 0.006f), Yellow);
            body.Disc(new Vector3(0f, HoleY, hd + 0.006f), 0.13f, 0.012f, Cream);
            body.Disc(new Vector3(0f, HoleY, hd + 0.008f), 0.108f, 0.012f, Dark);
            body.Disc(new Vector3(-0.16f, ControlsY, hd + 0.006f), 0.095f, 0.012f, Cream);
            body.Box(new Vector3(0.16f, ControlsY, hd + 0.007f), new Vector3(0.13f, 0.2f, 0.014f), Metal);
            body.Box(new Vector3(0.16f, ControlsY + 0.04f, hd + 0.0145f), new Vector3(0.014f, 0.07f, 0.004f), Dark);
            body.Box(new Vector3(0.16f, ControlsY - 0.06f, hd + 0.0145f), new Vector3(0.07f, 0.03f, 0.006f), Yellow);

            var glass = new Builder();
            glass.Box(new Vector3(0f, postY, hd - 0.012f), new Vector3(W - 0.07f, postH, 0.005f), 0);
            glass.Box(new Vector3(0f, postY, -(hd - 0.012f)), new Vector3(W - 0.07f, postH, 0.005f), 0);
            glass.Box(new Vector3(hw - 0.012f, postY, 0f), new Vector3(0.005f, postH, D - 0.07f), 0);
            glass.Box(new Vector3(-(hw - 0.012f), postY, 0f), new Vector3(0.005f, postH, D - 0.07f), 0);

            var knob = new Builder();
            knob.Disc(new Vector3(0f, 0f, 0.0175f), 0.065f, 0.035f, Knob);
            knob.WornBox(new Vector3(0f, 0f, 0.047f), new Vector3(0.118f, 0.03f, 0.024f));

            var funnel = new Builder();
            funnel.Funnel(hw - Wall, hd - Wall, PitFloor + FunnelRise, PitFloor, Floor);

            AssetDatabase.DeleteAsset(MeshAsset);
            var bodyMesh = body.Build("CapsuleMachine_Body");
            AssetDatabase.CreateAsset(bodyMesh, MeshAsset);
            var glassMesh = glass.Build("CapsuleMachine_Glass");
            var knobMesh = knob.Build("CapsuleMachine_Knob");
            var funnelMesh = funnel.Build("CapsuleMachine_Funnel");
            AssetDatabase.AddObjectToAsset(glassMesh, MeshAsset);
            AssetDatabase.AddObjectToAsset(knobMesh, MeshAsset);
            AssetDatabase.AddObjectToAsset(funnelMesh, MeshAsset);

            var bodyMat = Lit("CapsuleBody", Color.white, 0.3f);
            bodyMat.SetTexture("_BaseMap", PaintTexture());
            AssetDatabase.DeleteAsset(PaletteAsset);
            EditorUtility.SetDirty(bodyMat);
            var glassMat = Lit("CapsuleGlass", new Color(0.82f, 0.94f, 1f, 0.13f), 0.95f);
            MakeTransparent(glassMat);
            var ballMats = new Material[BallColors.Length];
            for (int i = 0; i < BallColors.Length; i++) ballMats[i] = Lit("CapsuleBall_" + i, BallColors[i], 0.55f);
            var bombMat = Lit("CapsuleBall_Bomb", new Color(0.07f, 0.07f, 0.08f), 0.5f);

            string physicsPath = Folder + "/CapsuleBall.physicMaterial";
            var physics = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(physicsPath);
            if (physics == null)
            {
                physics = new PhysicsMaterial("CapsuleBall");
                AssetDatabase.CreateAsset(physics, physicsPath);
            }
            physics.bounciness = 0.35f;
            physics.dynamicFriction = 0.25f;
            physics.staticFriction = 0.25f;
            EditorUtility.SetDirty(physics);

            var primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sphere = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            var root = new GameObject("CapsuleMachine");
            try
            {
                var bodyGo = Part(root.transform, "Body", bodyMesh, bodyMat, Vector3.zero, true);
                var glassGo = Part(root.transform, "Glass", glassMesh, glassMat, Vector3.zero, false);
                var knobGo = Part(root.transform, "Knob", knobMesh, bodyMat, new Vector3(-0.16f, ControlsY, hd + 0.012f), true);
                var exit = Part(root.transform, "ExitBall", sphere, ballMats[0], new Vector3(0f, HoleY - 0.108f + BallRadius + 0.004f, hd + 0.012f), true);
                exit.transform.localScale = Vector3.one * (BallRadius * 2f);

                var balls = new GameObject("Balls");
                balls.transform.SetParent(root.transform, false);
                balls.transform.localPosition = new Vector3(0f, PitFloor, 0f);

                Collider(root.transform, "ColBody", new Vector3(0f, PitFloor * 0.5f, 0f), new Vector3(W + 0.02f, PitFloor, D + 0.02f));
                Collider(root.transform, "ColCap", new Vector3(0f, (GlassTop + Top) * 0.5f, 0f), new Vector3(W + 0.04f, Top - GlassTop, D + 0.04f));
                Collider(root.transform, "ColFront", new Vector3(0f, postY, hd - Wall * 0.5f), new Vector3(W, postH, Wall));
                Collider(root.transform, "ColBack", new Vector3(0f, postY, -(hd - Wall * 0.5f)), new Vector3(W, postH, Wall));
                Collider(root.transform, "ColRight", new Vector3(hw - Wall * 0.5f, postY, 0f), new Vector3(Wall, postH, D));
                Collider(root.transform, "ColLeft", new Vector3(-(hw - Wall * 0.5f), postY, 0f), new Vector3(Wall, postH, D));
                var funnelGo = new GameObject("ColFunnel");
                funnelGo.transform.SetParent(root.transform, false);
                funnelGo.AddComponent<MeshCollider>().sharedMesh = funnelMesh;

                var sign = new GameObject("Sign");
                sign.transform.SetParent(root.transform, false);
                sign.transform.localPosition = new Vector3(0f, (GlassTop + 0.02f + Top) * 0.5f, hd + 0.0275f);
                sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var text = sign.AddComponent<TextMeshPro>();
                text.font = TMP_Settings.defaultFontAsset;
                text.text = "PRIZE CAPSULE";
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.color = Palette[Red];
                text.enableAutoSizing = true;
                text.fontSizeMin = 0.1f;
                text.fontSizeMax = 2f;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(W - 0.14f, 0.07f);

                var machine = root.AddComponent<SlotMachine>();
                machine.Body = bodyGo.GetComponent<MeshFilter>();
                machine.BallRoot = balls.transform;
                machine.Knob = knobGo.transform;
                machine.ExitBall = exit.transform;
                machine.PitSize = new Vector3(W - Wall * 2f - 0.01f, GlassTop - PitFloor, D - Wall * 2f - 0.01f);
                machine.PitFloor = FunnelRise;
                machine.BallRadius = BallRadius;
                machine.BallMesh = sphere;
                machine.PrizeMaterials = ballMats;
                machine.BombMaterial = bombMat;
                machine.BallPhysics = physics;
                glassGo.GetComponent<MeshRenderer>().receiveShadows = false;
                bodyGo.GetComponent<MeshRenderer>().receiveShadows = false;
                knobGo.GetComponent<MeshRenderer>().receiveShadows = false;

                PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("SortThem: capsule machine prefab built at " + Prefab);
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static void Collider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        static Material Lit(string name, Color color, float smoothness)
        {
            string path = Paths.Materials + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void MakeTransparent(Material mat)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
        }

        static float Fbm(float x, float y)
        {
            float sum = 0f, amp = 0.5f;
            for (int i = 0; i < 4; i++)
            {
                sum += amp * Mathf.PerlinNoise(x, y);
                x = x * 2.03f + 17.1f;
                y = y * 2.03f + 9.7f;
                amp *= 0.5f;
            }
            return sum / 0.9375f;
        }

        static Texture2D PaintTexture()
        {
            var px = new Color[PaintW * PaintH];
            int split = Mathf.RoundToInt(PaintW * PaintSplit);
            var red = Palette[Red];
            var rng = new System.Random(11);
            for (int y = 0; y < PaintH; y++)
                for (int x = 0; x < PaintW; x++)
                {
                    if (x >= split) { px[y * PaintW + x] = Palette[Mathf.Min(Palette.Length - 1, y * Palette.Length / PaintH)]; continue; }
                    float tone = 0.86f + 0.24f * Fbm(x / 110f, y / 110f);
                    float blot = Fbm(x / 40f + 50f, y / 75f + 20f);
                    if (blot > 0.6f) tone -= (blot - 0.6f) * 0.45f;
                    tone += ((float)rng.NextDouble() - 0.5f) * 0.035f;
                    var c = red * tone;
                    c.a = 1f;
                    px[y * PaintW + x] = c;
                }
            var worn = new Color(0.95f, 0.72f, 0.58f);
            var dark = new Color(0.32f, 0.07f, 0.04f);
            for (int i = 0; i < 40; i++)
            {
                int sx = rng.Next(split), sy = rng.Next(PaintH), len = 25 + rng.Next(i % 5 == 0 ? 320 : 110), width = 1 + rng.Next(2);
                float strength = 0.12f + (float)rng.NextDouble() * 0.33f, seed = (float)rng.NextDouble() * 100f;
                for (int k = 0; k < len; k++)
                {
                    int y = (sy + k) % PaintH;
                    if (Mathf.PerlinNoise(k / 7f, seed) < 0.38f) continue;
                    for (int dx = 0; dx < width; dx++)
                    {
                        int x = sx + dx;
                        if (x >= split) continue;
                        px[y * PaintW + x] = Color.Lerp(px[y * PaintW + x], worn, strength);
                    }
                }
            }
            for (int i = 0; i < 130; i++)
            {
                int cx = rng.Next(split), cy = rng.Next(PaintH), r = 1 + rng.Next(3);
                var tint = i % 3 == 0 ? dark : worn;
                float strength = 0.25f + (float)rng.NextDouble() * 0.45f;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int x = cx + dx, y = (cy + dy + PaintH) % PaintH;
                        if (x < 0 || x >= split) continue;
                        px[y * PaintW + x] = Color.Lerp(px[y * PaintW + x], tint, strength);
                    }
            }
            var knobColor = Palette[Knob];
            var metal = new Color(0.80f, 0.81f, 0.84f);
            for (int y = WearBand; y < PaintH; y++)
                for (int x = 0; x < split; x++) px[y * PaintW + x] = knobColor;
            foreach (var tile in new[] { WearLong, WearSquare })
                for (int y = 0; y < tile.height; y++)
                    for (int x = 0; x < tile.width; x++)
                    {
                        float dx = Mathf.Min(x + 0.5f, tile.width - x - 0.5f), dy = Mathf.Min(y + 0.5f, tile.height - y - 0.5f);
                        float d = Mathf.Min(dx, dy);
                        float along = dx < dy ? (y + 0.5f) / tile.height : (x + 0.5f) / tile.width;
                        float middle = Mathf.Sin(Mathf.PI * along);
                        float noise = Fbm((tile.x + x) / 5f, (tile.y + y) / 5f);
                        float reach = (1.2f + 6.5f * middle) * (0.25f + 1.3f * noise);
                        float k = Mathf.Clamp01(reach - d);
                        if (k <= 0f) continue;
                        float shade = 0.92f + 0.12f * Mathf.PerlinNoise(x / 3f, y / 3f + 40f);
                        px[(tile.y + y) * PaintW + tile.x + x] = Color.Lerp(knobColor, metal * shade, k);
                    }
            for (int y = 0; y < WearRound.height; y++)
                for (int x = 0; x < WearRound.width; x++)
                {
                    float half = WearRound.width * 0.5f;
                    float ox = x + 0.5f - half, oy = y + 0.5f - half;
                    float d = half - Mathf.Sqrt(ox * ox + oy * oy);
                    float noise = Fbm((WearRound.x + x) / 4f, (WearRound.y + y) / 4f);
                    float k = Mathf.Clamp01(4.5f * (0.2f + 1.3f * noise) - d);
                    if (k <= 0f) continue;
                    px[(WearRound.y + y) * PaintW + WearRound.x + x] = Color.Lerp(knobColor, metal, k);
                }
            var tex = new Texture2D(PaintW, PaintH, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(PaintAsset, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(PaintAsset, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PaintAsset);
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(PaintAsset);
        }
    }
}
