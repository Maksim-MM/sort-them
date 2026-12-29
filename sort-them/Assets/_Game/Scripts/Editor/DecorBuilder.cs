using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SortThem.Editor
{
    public static class DecorBuilder
    {
        public const string RootName = "Decor";
        const string ModelPath = "Assets/_Game/Art/Models/Decor/Decor.fbx";
        const string AtlasPath = "Assets/_Game/Art/Textures/DecorAtlas.png";
        const string ModelPath2 = "Assets/_Game/Art/Models/Decor/Decor2.fbx";
        const string AtlasPath2 = "Assets/_Game/Art/Textures/DecorAtlas2.png";
        const float BeamBottom = 4.67f, StripY = 4.36f, RackTop = 2.12f;

        static readonly HashSet<string> ProbeLit = new HashSet<string>
        {
            "Lamp", "Bunting", "TireStack", "TiresSmall", "CupTallGold", "CupTallSilver", "CupWideSilver", "CupWideBronze", "CupSlimGold", "CupSlimBronze", "Lantern", "Gumball", "Plant", "PencilCup",
            "ToolBoxRed", "ToolBoxBlue", "ToolChestRed", "ToolChestTeal", "Banner0", "Banner1", "Banner2", "Banner3", "BulbString", "WheelClock", "ClockHour", "ClockMinute", "ClockSecond",
            "WheelWire", "WheelRally", "WheelSteel", "WheelStack", "PumpOld", "WoodRacer", "PotSnake", "PotFlowers", "NeonCar", "NeonGarage", "NeonTurbo", "NeonOpen", "CrateA", "CrateB", "CrateParts",
            "SteerBanjo", "SteerWood", "SteerCruiser", "SteerRace", "SteerBrass", "SignLane", "SignPiston", "HelmetRed", "HelmetWhite", "HelmetOpen", "ToolTote", "DeskLamp", "OilCans", "Oiler", "HowToFrame"
        };

        static readonly HashSet<string> NoShadow = new HashSet<string> { "HowToFrame", "Lamp", "Bunting", "PencilCup", "BulbString", "NeonCar", "NeonGarage", "NeonTurbo", "NeonOpen", "ClockHour", "ClockMinute", "ClockSecond" };

        static Dictionary<string, Mesh> _meshes;
        static HashSet<string> _second;
        static Material _atlas, _glow, _glass, _metal, _atlas2, _metal2, _gloss, _neon;

        [MenuItem("SortThem/4i. Build Decor")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) return;
            Import();
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == RootName) Object.DestroyImmediate(go);
            var root = new GameObject(RootName).transform;

            Ceiling(Group(root, "Ceiling"));
            Walls(Group(root, "Signs"));
            RackTops(Group(root, "RackTops"));
            RackEnd(Group(root, "RackEnd"));
            Floor(Group(root, "Floor"));

            WestCeiling(Group(root, "WestCeiling"));
            WestWalls(Group(root, "WestSigns"));
            var westTops = Group(root, "WestRackTops");
            WestRackTops(westTops);
            LightFromAisle(westTops);
            WestFloor(Group(root, "WestFloor"));
            Blockers(Group(root, "Blockers"));

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            int count = root.GetComponentsInChildren<MeshRenderer>().Length;
            long tris = root.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
            Debug.Log("SortThem: decor built, objects " + count + ", triangles " + tris);
        }

        static void Import()
        {
            ImportAtlas(AtlasPath);
            ImportAtlas(AtlasPath2);
            _atlas = EditorAssets.Textured("Decor", AtlasPath, Color.white, 0.25f);
            _metal = Metal("DecorMetal", AtlasPath);
            _atlas2 = EditorAssets.Textured("Decor2", AtlasPath2, Color.white, 0.25f);
            _metal2 = Metal("Decor2Metal", AtlasPath2);
            _gloss = EditorAssets.Textured("Decor2Gloss", AtlasPath2, Color.white, 0.8f, false, true);
            _neon = Neon("Decor2Neon", AtlasPath2);
            _glow = AssetDatabase.LoadAssetAtPath<Material>(Paths.Materials + "/Room_LampGlow.mat");
            _glass = AssetDatabase.LoadAssetAtPath<Material>(Paths.Materials + "/CapsuleGlass.mat");

            ImportModel(ModelPath);
            ImportModel(ModelPath2);
            _meshes = Meshes(ModelPath).ToDictionary(m => m.name, m => m);
            _second = new HashSet<string>();
            foreach (var m in Meshes(ModelPath2))
            {
                _meshes[m.name] = m;
                _second.Add(m.name);
            }
        }

        static IEnumerable<Mesh> Meshes(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>();

        static Material Metal(string name, string atlas)
        {
            var mat = EditorAssets.Textured(name, atlas, Color.white, 0.82f, false, true);
            mat.SetFloat("_Metallic", 1f);
            return mat;
        }

        static Material Neon(string name, string atlas)
        {
            var mat = EditorAssets.Textured(name, atlas, Color.white, 0f, true);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.Zero);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        static void ImportAtlas(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.ignoreMipmapLimit && ti.GetPlatformTextureSettings("WebGL").overridden) return;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 2048;
            ti.ignoreMipmapLimit = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var web = ti.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = 2048;
            web.format = TextureImporterFormat.DXT1Crunched;
            web.compressionQuality = 75;
            ti.SetPlatformTextureSettings(web);
            ti.SaveAndReimport();
        }

        static void ImportModel(string path)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            if (mi.generateSecondaryUV && !mi.importAnimation) return;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.isReadable = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.generateSecondaryUV = true;
            mi.secondaryUVHardAngle = 88f;
            mi.secondaryUVAngleDistortion = 8f;
            mi.secondaryUVAreaDistortion = 15f;
            mi.secondaryUVPackMargin = 8f;
            mi.SaveAndReimport();
        }

        static Transform Group(Transform root, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            return t;
        }

        static GameObject Put(Transform parent, string mesh, Vector3 pos, float yaw, float tilt = 0f, float scale = 1f)
        {
            var go = new GameObject(mesh);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, tilt));
            go.transform.localScale = Vector3.one * scale;
            if (!_meshes.ContainsKey(mesh + "~Metal") && !_meshes.ContainsKey(mesh + "~Gloss") && !_meshes.ContainsKey(mesh + "~Glow") && !_meshes.ContainsKey(mesh + "~Neon"))
            {
                Render(go, mesh, _meshes[mesh], _second.Contains(mesh) ? new[] { _atlas2 } : mesh == "Gumball" ? new[] { _atlas, _glass } : mesh.StartsWith("Cup") ? new[] { _metal, _atlas } : _meshes[mesh].subMeshCount > 1 ? new[] { _atlas, _glow } : new[] { _atlas });
                return go;
            }
            foreach (var (part, mat) in new[] { ("", _atlas2), ("~Metal", _metal2), ("~Gloss", _gloss), ("~Glow", _glow), ("~Neon", _neon) })
            {
                if (!_meshes.TryGetValue(mesh + part, out var m)) continue;
                var child = new GameObject(mesh + part);
                child.transform.SetParent(go.transform, false);
                Render(child, mesh, m, new[] { mat });
            }
            return go;
        }

        static void Render(GameObject go, string mesh, Mesh m, Material[] mats)
        {
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            bool probes = ProbeLit.Contains(mesh);
            var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            if (!NoShadow.Contains(mesh)) flags |= StaticEditorFlags.ContributeGI;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            mr.receiveGI = probes ? ReceiveGI.LightProbes : ReceiveGI.Lightmaps;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            mr.scaleInLightmap = 1f;
            mr.shadowCastingMode = NoShadow.Contains(mesh) ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        static void Solid(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
        }

        static void Blockers(Transform g)
        {
            Blocker(g, "PumpOldCorner", new Vector3(-13.6f, 2.45f, -13.6f), 45f, new Vector3(2.2f, 4.9f, 1.4f));
            Blocker(g, "PumpBack", new Vector3(6.93f, 2.45f, -13.73f), 0f, new Vector3(0.78f, 4.9f, 0.54f));
            Blocker(g, "PlantCorner", new Vector3(-13.7f, 2.45f, 16.17f), 0f, new Vector3(0.6f, 4.9f, 0.66f));
        }

        static void Blocker(Transform g, string name, Vector3 pos, float yaw, Vector3 size)
        {
            var t = Group(g, name);
            t.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Solid(t.gameObject, Vector3.zero, size);
        }

        static void Ceiling(Transform g)
        {
            var beams = GameObject.Find("Room/Beams").transform;
            foreach (Transform t in beams)
            {
                bool body = t.name.StartsWith("LampBody_"), glow = t.name.StartsWith("LampGlow_");
                if (!body && !glow) continue;
                var mr = t.GetComponent<MeshRenderer>();
                mr.enabled = false;
                if (glow) Put(g, "Lamp", new Vector3(mr.bounds.center.x, BeamBottom, mr.bounds.center.z), 0f);
            }
            float z = (LevelBuilder.Min + LevelBuilder.Inner) * 0.5f;
            foreach (float x in new[] { 0.7f, 4.7f, 8.7f, 12.7f }) Put(g, "Bunting", new Vector3(x, 4.62f, z), 90f);
        }

        static void Walls(Transform g)
        {
            float south = LevelBuilder.Min + 0.022f, north = LevelBuilder.Inner - 0.022f, east = LevelBuilder.Max - 0.022f;
            Row(g, "Sign5 Sign6 Checker Sign0 Sign2 Sign1", 7.35f, 16.05f, x => new Vector3(x, StripY, south), 0f);
            Row(g, "Sign3 Sign2 Checker Sign8 Sign4", -2.0f, 6.6f, x => new Vector3(x, StripY, south), 0f);
            Row(g, "Sign4 Checker Sign8 Sign6 Sign3", 6.95f, 15.9f, x => new Vector3(x, StripY, north), 180f);
            Row(g, "Sign0 Sign6 Checker Sign5 Sign2", -1.1f, 6.1f, x => new Vector3(x, StripY, north), 180f);
            Row(g, "Sign2 Sign7 Checker Sign3 Checker Sign1 Sign6", -13.4f, -2.1f, z => new Vector3(east, StripY, z), 270f);
            Put(g, "Sign4", new Vector3(15.88f, 1.98f, south), 0f, 2.5f);
            Put(g, "Sign7", new Vector3(15.87f, 1.40f, south), 0f, -2f);
        }

        static void Row(Transform g, string names, float from, float to, System.Func<float, Vector3> at, float yaw)
        {
            var list = names.Split(' ');
            float total = list.Sum(Width);
            float space = (to - from - total) / list.Length;
            float x = from + space * 0.5f;
            foreach (var n in list)
            {
                float w = Width(n);
                var pos = at(x + w * 0.5f);
                if (n.StartsWith("Steer")) pos.y -= 0.03f;
                if (n.StartsWith("Neon")) pos += Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.03f;
                Put(g, n, pos, yaw);
                x += w + space;
            }
        }

        static float Width(string mesh) => (_meshes.TryGetValue(mesh, out var m) ? m : _meshes[mesh + "~Neon"]).bounds.size.x;

        static void RackTops(Transform g)
        {
            const float south = -13.36f, extreme = -8.41f, rally = -7.09f, gtr = -2.14f;

            Set(g, 14.6f, south, 0f, ("TiresSmall", 0f, 0f, 0f, 6f, null));
            Set(g, 13.5f, south, 0f, ("CupTallGold", -0.12f, 0f, 0f, -8f, null), ("CupSlimBronze", 0.22f, 0f, 0.1f, 14f, null));
            Set(g, 8.75f, south, 0f, ("ToyBox0", -0.25f, 0f, 0f, 5f, null), ("ToyBox3", 0.23f, 0f, 0.05f, -9f, null), ("ToyBox4", -0.17f, 0.25f, -0.01f, 15f, null));
            Set(g, 7.8f, south, 0f, ("WindowBox1", 0f, 0f, 0.06f, 11f, "car_muscle_07"));

            Set(g, 5.95f, south, 0f, ("WindowBox0", 0f, 0f, 0f, 4f, "car_police_00"), ("WindowBox2", -0.05f, 0.245f, 0.01f, -9f, "car_rally_00"));
            Set(g, 5.2f, south, 0f, ("ToyBox5", 0f, 0f, 0.07f, -16f, null));
            Set(g, -0.1f, south, 0f, ("CupTallSilver", 0f, 0f, 0f, 10f, null));

            Set(g, 5.95f, extreme, 180f, ("TiresSmall", 0f, 0f, 0f, -8f, null));
            Set(g, 4.95f, extreme, 180f, ("ToyBox1", 0f, 0f, 0f, -7f, null), ("ToyBox2", 0.05f, 0.25f, 0.01f, 10f, null));
            Set(g, -0.4f, extreme, 180f, ("WindowBox3", 0f, 0f, 0f, 8f, "car_supercars_00"), ("ToyBox4", 0.55f, 0f, -0.05f, -13f, null));

            Set(g, 5.3f, rally, 0f, ("DisplayCard0", -0.3f, 0f, 0f, 7f, "car_hatchbacks_00"), ("DisplayCard2", 0.27f, 0f, 0.04f, -6f, "car_classicsport_00"), ("ToyBox3", 0.82f, 0f, -0.02f, 19f, null));
            Set(g, -0.1f, rally, 0f, ("CupWideBronze", -0.2f, 0f, 0f, 5f, null), ("CupSlimGold", 0.2f, 0f, 0.09f, -12f, null));

            Set(g, 5.8f, gtr, 180f, ("WindowBox4", 0f, 0f, 0f, -6f, "car_pickups_00"), ("ToyBox0", 0.06f, 0.245f, 0f, 9f, null));
            Set(g, 5.05f, gtr, 180f, ("DisplayCard1", 0f, 0f, 0.03f, 9f, "car_service_08"));
            Set(g, 0.2f, gtr, 180f, ("TiresSmall", 0f, 0f, 0f, 10f, null));
            Set(g, -0.55f, gtr, 180f, ("CupWideSilver", 0f, 0f, 0.05f, -9f, null));
        }

        static void Set(Transform g, float x, float z, float yaw, params (string mesh, float x, float y, float z, float yaw, string car)[] items)
        {
            var origin = new Vector3(x, RackTop, z);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            foreach (var i in items)
            {
                var go = Put(g, i.mesh, origin + turn * new Vector3(i.x, i.y, i.z), yaw + i.yaw, 0f, i.mesh.StartsWith("ToyBox") ? 1.25f : 1f);
                if (i.car == null) continue;
                var packed = go.AddComponent<PackedCar>();
                packed.Car = AssetDatabase.LoadAssetAtPath<CarItemData>(Paths.Cars + "/" + i.car + ".asset");
                packed.Floor = i.mesh.StartsWith("DisplayCard") ? 0.024f : 0.058f;
                packed.Show();
            }
        }

        static void RackEnd(Transform g)
        {
            const float x = 6.525f;
            HowTo(g, new Vector3(x, 1.44f, -7.75f), 90f);
            var big = Put(g, "CartonL", new Vector3(6.86f, 0f, -8.12f), 96f);
            Solid(big, new Vector3(0f, 0.31f, 0f), new Vector3(0.52f, 0.62f, 0.4f));
            Put(g, "CartonS", new Vector3(6.85f, 0.362f, -8.14f), 84f);
        }

        const string BoardPath = "Assets/_Game/Art/Textures/HowToBoard.png";
        const float BoardWidth = 1.56f, BoardHeight = 1.104f, BoardPixels = 2048f;

        public static GameObject HowTo(Transform g, Vector3 pos, float yaw)
        {
            if (_meshes == null) Import();
            ImportBoard();
            var root = Put(g, "HowToFrame", pos, yaw);
            root.name = "HowToBoard";
            var anchor = Child(root.transform, "ProbeAnchor", new Vector3(0f, 0f, 1f));

            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "Face";
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(root.transform, false);
            face.transform.localPosition = new Vector3(0f, 0f, 0.004f);
            face.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            face.transform.localScale = new Vector3(BoardWidth, BoardHeight, 1f);
            GameObjectUtility.SetStaticEditorFlags(face, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            face.GetComponent<MeshRenderer>().sharedMaterial = EditorAssets.Textured("HowToBoard", BoardPath, Color.white, 0.1f);
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>())
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.lightProbeUsage = LightProbeUsage.BlendProbes;
                mr.probeAnchor = anchor;
            }

            var content = Child(root.transform, "Content", new Vector3(0f, 0f, 0.01f));
            content.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var board = root.AddComponent<HowToBoard>();
            board.Font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(FontAtlasTool.BoardFontPath);
            board.Content = content.gameObject;
            board.Title = BoardText(content, "Title", board.Font, 1024f, 122f, 1480f, 190f, 1.7f, TMPro.TextAlignmentOptions.Center, new Color32(250, 206, 86, 255));
            board.Lines = new TMPro.TextMeshPro[4];
            for (int i = 0; i < 4; i++)
                board.Lines[i] = BoardText(content, "Line" + (i + 1), board.Font, 1384f, 446f + 262f * i, 1240f, 236f, 0.95f, TMPro.TextAlignmentOptions.Left, new Color32(236, 236, 228, 255));
            board.Refresh();
            return root;
        }

        static Transform Child(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static TMPro.TextMeshPro BoardText(Transform parent, string name, TMPro.TMP_FontAsset font, float px, float py, float width, float height, float size, TMPro.TextAlignmentOptions align, Color color)
        {
            const float k = BoardWidth / BoardPixels;
            var text = Child(parent, name, new Vector3((px - BoardPixels * 0.5f) * k, BoardHeight * 0.5f - py * k, 0f)).gameObject.AddComponent<TMPro.TextMeshPro>();
            if (font != null) text.font = font;
            text.rectTransform.sizeDelta = new Vector2(width, height) * k;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TMPro.TextWrappingModes.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.4f;
            text.fontSizeMax = size;
            text.lineSpacing = -18f;
            var r = text.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return text;
        }

        static void ImportBoard()
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(BoardPath);
            if (ti.GetPlatformTextureSettings("WebGL").overridden) return;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 2048;
            ti.ignoreMipmapLimit = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var web = ti.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = 1024;
            web.format = TextureImporterFormat.DXT1Crunched;
            web.compressionQuality = 75;
            ti.SetPlatformTextureSettings(web);
            ti.SaveAndReimport();
        }

        static void Floor(Transform g)
        {
            var pump = Put(g, "Pump", new Vector3(6.93f, 0f, -13.46f), 0f);
            Solid(pump, new Vector3(0f, 0.93f, 0f), new Vector3(0.56f, 1.86f, 0.42f));
            var tires = Put(g, "TireStack", new Vector3(15.85f, 0f, -13.47f), -18f);
            Solid(tires, new Vector3(0f, 0.37f, 0.16f), new Vector3(0.76f, 0.74f, 1.08f));
            var board = Put(g, "AFrame", new Vector3(8.95f, 0f, -3.75f), 155f);
            Solid(board, new Vector3(0f, 0.52f, 0f), new Vector3(0.62f, 1.04f, 0.5f));
            var plant = Put(g, "Plant", new Vector3(15.6f, 0f, -2.4f), 0f);
            Solid(plant, new Vector3(0f, 0.5f, 0f), new Vector3(0.46f, 1f, 0.46f));
            var gum = Put(g, "Gumball", new Vector3(15.95f, 0f, -4.5f), 270f);
            Solid(gum, new Vector3(0f, 0.63f, 0f), new Vector3(0.36f, 1.26f, 0.36f));
            Put(g, "Mat", new Vector3(13.53f, 0f, -2.3f), 180f);
            Put(g, "CartonS", new Vector3(8.95f, 0.9f, -2.66f), 186f);
            Put(g, "PencilCup", new Vector3(10.3f, 0.9f, -2.72f), 180f);
        }

        static void WestCeiling(Transform g)
        {
            float x = (LevelBuilder.Min + LevelBuilder.Inner) * 0.5f;
            foreach (float z in new[] { -11.92f, -3.58f, 4.5f, 12.5f }) Put(g, "BulbString", new Vector3(x, 4.63f, z), 0f);

            Put(g, "Banner0", new Vector3(-11.5f, BeamBottom, -7.75f), 0f);
            Put(g, "Banner2", new Vector3(-4.0f, BeamBottom, -7.75f), 0f);
            Put(g, "Banner1", new Vector3(-6.4f, BeamBottom, -9.83f), 0f);
            Put(g, "Banner3", new Vector3(x, BeamBottom, -1.5f), 180f);
            Put(g, "Banner1", new Vector3(-10.9f, BeamBottom, 8.5f), 180f);
            Put(g, "Banner0", new Vector3(-4.6f, BeamBottom, 8.5f), 180f);

            Put(g, "SignLane", new Vector3(-10.88f, BeamBottom, 0.5f), 180f);
            Put(g, "SignPiston", new Vector3(-4.63f, BeamBottom, 0.5f), 180f);

            var clock = Put(g, "WheelClock", new Vector3(x, BeamBottom, x), 0f);
            var face = clock.AddComponent<WallClock>();
            face.Hour = Hand(clock, "ClockHour");
            face.Minute = Hand(clock, "ClockMinute");
            face.Second = Hand(clock, "ClockSecond");
            face.Show(10, 9, 35);
        }

        static Transform Hand(GameObject clock, string mesh)
        {
            var hand = Put(clock.transform, mesh, Vector3.zero, 0f);
            hand.transform.localPosition = new Vector3(0f, -1.08f, 0.04f);
            GameObjectUtility.SetStaticEditorFlags(hand, 0);
            return hand.transform;
        }

        static void WestWalls(Transform g)
        {
            float west = LevelBuilder.Min + 0.022f, east = LevelBuilder.Inner - 0.022f, north = LevelBuilder.Max - 0.022f;
            Row(g, "SignClassic NeonTurbo Checker NeonGarage SignPit SteerWood", -13.6f, -2.6f, x => new Vector3(x, StripY, west), 0f);
            Row(g, "SteerBrass Checker SignSpare NeonOpen Number71 Sign1", -13.6f, -2.5f, z => new Vector3(west, StripY, z), 90f);
            Row(g, "Sign0 SteerBanjo Checker Number24 SteerCruiser Plates", -2.0f, 6.8f, z => new Vector3(west, StripY, z), 90f);
            Row(g, "SteerRace Sign5 Checker SteerWood Number15 Sign2", 7.3f, 16.1f, z => new Vector3(west, StripY, z), 90f);
            Row(g, "SteerCruiser SignSpare Checker NeonCar SteerBrass Number24", -1.2f, 6.8f, z => new Vector3(east, StripY, z), 270f);
            Row(g, "Number71 SteerWood Checker Sign4 SteerBanjo SignClassic", 7.3f, 16.1f, z => new Vector3(east, StripY, z), 270f);
            Row(g, "Sign3 SteerBrass Checker Number15 SteerCruiser Checker SteerRace SignPit", -13.6f, -1.9f, x => new Vector3(x, StripY, north), 180f);

            const float end = -1.385f, back = 15.465f;
            Put(g, "SignPit", new Vector3(-8.22f, 1.74f, end), 180f);
            ByProbes(Put(g, "Poster0", new Vector3(-8.22f, 1.14f, end), 180f));
            ByProbes(Put(g, "Poster2", new Vector3(-7.28f, 1.72f, end), 180f));
            Put(g, "Plates", new Vector3(-7.28f, 1.18f, end), 180f);
            ByProbes(Put(g, "Poster1", new Vector3(-8.22f, 1.5f, back), 0f));
            ByProbes(Put(g, "Poster3", new Vector3(-7.28f, 1.5f, back), 0f));
        }

        public static int LightFromAisle(Transform g)
        {
            foreach (Transform item in g)
            {
                var p = item.position;
                var toAisle = p.z < -13f ? Vector3.forward : p.x < -13f || p.x > -7.75f && p.x < -6f ? Vector3.right : Vector3.left;
                var anchor = item.Find("ProbeAnchor");
                if (!anchor)
                {
                    anchor = new GameObject("ProbeAnchor").transform;
                    anchor.SetParent(item, false);
                }
                anchor.position = p + toAisle + Vector3.up * 0.4f;
                foreach (var mr in item.GetComponentsInChildren<MeshRenderer>())
                    if (mr.receiveGI == ReceiveGI.LightProbes) mr.probeAnchor = anchor;
            }
            return g.childCount;
        }

        static void ByProbes(GameObject go) => go.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;

        static void WestRackTops(Transform g)
        {
            const float police = -13.36f, outer = -13.36f, left = -8.41f, right = -7.09f, inner = -2.14f;

            Set(g, -10.15f, police, 0f, ("ToolChestRed", -0.6f, 0f, -0.05f, 6f, null), ("HelmetOpen", 0f, 0f, 0f, 24f, null), ("WheelWire", 0.5f, 0f, 0f, 12f, null));
            Set(g, -4.35f, police, 0f, ("CrateA", 0.6f, 0f, -0.05f, -5f, null), ("CrateB", 0.55f, 0.33f, -0.06f, 8f, null), ("ToolTote", -0.02f, 0f, 0.02f, 9f, null), ("PotFlowers", -0.62f, 0f, 0f, 0f, null));

            Set(g, outer, -10.0f, 90f, ("WoodRacer", 0.3f, 0f, -0.1f, 5f, null), ("PotSnake", -0.68f, 0f, 0f, 0f, null));
            Set(g, outer, -4.25f, 90f, ("WindowBox3", 0.6f, 0f, 0f, -5f, "car_supercars_03"), ("WindowBox0", 0.08f, 0f, 0.03f, 7f, "car_police_03"), ("WindowBox1", 0.5f, 0.245f, 0f, 6f, "car_muscle_03"), ("DeskLamp", -0.55f, 0f, 0f, 160f, null));

            Set(g, outer, -0.35f, 90f, ("ToolBoxBlue", 0.45f, 0f, 0.03f, -11f, null), ("HelmetRed", -0.1f, 0f, 0f, -20f, null));
            Set(g, outer, 5.5f, 90f, ("Oiler", 0.35f, 0f, 0.02f, 8f, null), ("ToyBox1", -0.2f, 0f, 0f, -8f, null));
            Set(g, outer, 8.55f, 90f, ("DisplayCard0", 0.35f, 0f, 0f, 6f, "car_hatchbacks_03"), ("DisplayCard1", -0.25f, 0f, 0.03f, -9f, "car_service_03"));
            Set(g, outer, 14.45f, 90f, ("ToolChestTeal", 0.4f, 0f, -0.05f, -7f, null), ("PotSnake", -0.3f, 0f, 0f, 0f, null));

            Set(g, left, -0.4f, 270f, ("WheelSteel", 0.5f, 0f, 0f, -10f, null), ("ToolBoxRed", -0.1f, 0f, 0.02f, 8f, null));
            Set(g, left, 5.45f, 270f, ("CupTallGold", 0.1f, 0f, 0f, 7f, null), ("CupSlimBronze", 0.48f, 0f, 0.07f, 0f, null));
            Set(g, left, 8.55f, 270f, ("WindowBox2", 0f, 0f, 0f, 9f, "car_rally_03"), ("ToyBox2", 0.04f, 0.245f, 0f, -8f, null));
            Set(g, left, 14.5f, 270f, ("HelmetWhite", 0f, 0f, 0f, 22f, null));

            Set(g, right, -0.4f, 90f, ("ToyBox0", 0.25f, 0f, 0f, 6f, null), ("DeskLamp", -0.35f, 0f, 0f, -20f, null));
            Set(g, right, 5.45f, 90f, ("CrateParts", 0.2f, 0f, 0f, 7f, null), ("CupWideSilver", -0.4f, 0f, 0f, -6f, null));
            Set(g, right, 8.5f, 90f, ("TiresSmall", 0f, 0f, 0f, 5f, null));
            Set(g, right, 14.45f, 90f, ("ToolTote", 0.32f, 0f, 0f, 10f, null), ("DisplayCard2", -0.35f, 0f, 0f, -7f, "car_classicsport_03"));

            Set(g, inner, -0.35f, 270f, ("WindowBox4", 0f, 0f, 0f, -7f, "car_pickups_03"), ("WheelRally", 0.55f, 0f, 0f, 10f, null));
            Set(g, inner, 5.5f, 270f, ("OilCans", 0.1f, 0f, 0f, 6f, null), ("CupSlimGold", -0.35f, 0f, 0.05f, 0f, null));
            Set(g, inner, 8.55f, 270f, ("PotFlowers", -0.3f, 0f, 0f, 0f, null), ("CupTallSilver", 0.25f, 0f, 0f, 9f, null));
            Set(g, inner, 14.45f, 270f, ("CrateA", -0.3f, 0f, -0.03f, 6f, null), ("HelmetOpen", 0.25f, 0f, 0f, -18f, null));
        }

        static void WestFloor(Transform g)
        {
            Fit(Put(g, "PumpOld", new Vector3(-13.05f, 0f, -13.05f), 45f), 1f);
            Fit(Put(g, "Plant", new Vector3(-12.1f, 0f, -13.4f), 70f), 0.34f);
            Fit(Put(g, "CrateParts", new Vector3(-11.52f, 0f, -13.68f), 4f), 1f);
            Fit(Put(g, "WheelStack", new Vector3(-13.6f, 0f, -12.2f), 38f), 0.78f);
            Fit(Put(g, "CrateB", new Vector3(-13.72f, 0f, -11.4f), 87f), 1f);
            Put(g, "ToolBoxBlue", new Vector3(-13.72f, 0.33f, -11.4f), 98f);

            Fit(Put(g, "CrateA", new Vector3(-13.72f, 0f, -2.8f), 93f), 1f);
            Put(g, "CrateB", new Vector3(-13.73f, 0.33f, -2.82f), 84f);
            Fit(Put(g, "WheelRally", new Vector3(-13.82f, 0f, -1.75f), 90f), 1f);
            Fit(Put(g, "CrateA", new Vector3(-2.88f, 0f, -13.72f), 4f), 1f);
            Put(g, "ToolBoxRed", new Vector3(-2.88f, 0.33f, -13.72f), -7f);
            Fit(Put(g, "WheelSteel", new Vector3(-1.8f, 0f, -13.82f), 0f), 1f);

            Fit(Put(g, "Plant", new Vector3(-13.4f, 0f, 15.98f), 20f, 0f, 0.8f), 0.34f);
            Fit(Put(g, "CrateB", new Vector3(-2.05f, 0f, 16.18f), 176f), 1f);
            Put(g, "CrateA", new Vector3(-2.03f, 0.33f, 16.19f), 187f);
        }

        static void Fit(GameObject go, float width)
        {
            var filters = go.GetComponentsInChildren<MeshFilter>();
            var b = filters[0].sharedMesh.bounds;
            foreach (var f in filters) b.Encapsulate(f.sharedMesh.bounds);
            Solid(go, b.center, new Vector3(b.size.x * width, b.size.y, b.size.z * width));
        }
    }
}
