using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SortThem.Editor
{
    public static class SignIcons
    {
        const string TexturePath = Paths.Root + "/Art/Textures/SignIcons.png";
        const int CellW = 1024;
        const int CellH = 512;
        const int Columns = 4;
        const int Rows = 4;
        const int Super = 2;
        const int Outline = 16;
        const int Margin = 12;
        const float Pitch = 12f;
        const float Yaw = 215f;
        const float Fov = 28f;
        const float IconHeight = 1.15f;
        const float TwoSidedIconHeight = 1.02f;
        const float TextMargin = 0.08f;
        const float PlateWidth = 3.6f;
        const float TwoSidedPlateWidth = 1.9f;

        static readonly Dictionary<string, string> Picks = new Dictionary<string, string>
        {
            { "cat_classicsport", "car_classicsport_00" },
            { "cat_extreme", "car_extreme_06" },
            { "cat_gta", "car_gta_03" },
            { "cat_gtr", "car_gtr_00" },
            { "cat_hatchbacks", "car_hatchbacks_08" },
            { "cat_muscle", "car_muscle_08" },
            { "cat_pickups", "car_pickups_09" },
            { "cat_police", "car_police_00" },
            { "cat_rally", "car_rally_00" },
            { "cat_sedans", "car_sedans_03" },
            { "cat_service", "car_service_08" },
            { "cat_special", "car_special_00" },
            { "cat_sportcoupe", "car_sportcoupe_05" },
            { "cat_supercars", "car_supercars_03" },
            { "cat_suv", "car_suv_05" },
            { "cat_vans", "car_vans_05" },
        };

        [MenuItem("SortThem/3k. Generate Sign Icons")]
        public static void Generate()
        {
            Write(TexturePath);
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = CellH;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 4096;
            importer.ignoreMipmapLimit = true;
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            importer.mipMapBias = -0.5f;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var platform in new[] { "WebGL", "Switch" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                settings.overridden = true;
                settings.maxTextureSize = 2048;
                settings.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SetPlatformTextureSettings(settings);
            }
            var sheet = new List<SpriteMetaData>();
            int i = 0;
            foreach (var id in Picks.Keys)
            {
                sheet.Add(new SpriteMetaData { name = id, rect = Cell(i), alignment = (int)SpriteAlignment.Center, pivot = Vector2.one * 0.5f });
                i++;
            }
#pragma warning disable 618
            importer.spritesheet = sheet.ToArray();
#pragma warning restore 618
            importer.SaveAndReimport();
            Debug.Log("SortThem: sign icons written to " + TexturePath);
        }

        [MenuItem("SortThem/4h. Add Sign Icons")]
        public static void AddToScene()
        {
            if (EditorApplication.isPlaying) return;
            foreach (var rack in Object.FindObjectsByType<RackController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Add(rack);
                EditorSceneManager.MarkSceneDirty(rack.gameObject.scene);
            }
        }

        public static void Add(RackController rack)
        {
            Sprite sprite = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(TexturePath))
                if (asset is Sprite s && s.name == rack.Category.CategoryID) sprite = s;
            if (sprite == null)
            {
                Debug.LogError("SortThem: no sign icon for " + rack.Category.CategoryID);
                return;
            }
            bool twoSided = rack.SignTextBack != null;
            var plate = rack.SignPlate.transform;
            plate.localScale = new Vector3(twoSided ? TwoSidedPlateWidth : PlateWidth, plate.localScale.y, plate.localScale.z);
            Place(rack, "SignIcon", rack.SignText, sprite);
            if (twoSided) Place(rack, "SignIconBack", rack.SignTextBack, sprite);
        }

        static void Place(RackController rack, string name, TMP_Text text, Sprite sprite)
        {
            var plate = rack.SignPlate.transform;
            float height = plate.localScale.y * (rack.SignTextBack != null ? TwoSidedIconHeight : IconHeight);
            float width = height * CellW / CellH;
            float edge = plate.localScale.x * 0.5f;
            var side = text.transform.localRotation * Vector3.right;
            var center = new Vector3(plate.localPosition.x, plate.localPosition.y, text.transform.localPosition.z);

            var old = rack.transform.Find(name);
            var go = old != null ? old.gameObject : new GameObject(name);
            go.transform.SetParent(rack.transform, false);
            go.transform.localPosition = center + side * (width * 0.5f - edge);
            go.transform.localRotation = text.transform.localRotation;
            go.transform.localScale = Vector3.one * height;
            var renderer = go.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;

            float room = edge * 2f - width - TextMargin;
            var rect = text.rectTransform;
            rect.sizeDelta = new Vector2(room, rect.sizeDelta.y);
            var at = center + side * (edge - TextMargin - room * 0.5f);
            rect.localPosition = new Vector3(at.x, rect.localPosition.y, at.z);
        }

        static Rect Cell(int i) => new Rect(i % Columns * CellW, (Rows - 1 - i / Columns) * CellH, CellW, CellH);

        public static void Write(string path)
        {
            var atlas = new Texture2D(CellW * Columns, CellH * Rows, TextureFormat.RGBA32, false);
            atlas.SetPixels32(new Color32[atlas.width * atlas.height]);
            var preview = new PreviewRenderUtility();
            try
            {
                preview.lights[0].intensity = 1.6f;
                preview.lights[0].transform.rotation = Quaternion.Euler(45f, 200f, 0f);
                preview.lights[1].intensity = 0.7f;
                preview.lights[1].transform.rotation = Quaternion.Euler(20f, 90f, 0f);
                preview.ambientColor = new Color(0.55f, 0.55f, 0.55f);
                int i = 0;
                foreach (var carId in Picks.Values)
                {
                    var car = AssetDatabase.LoadAssetAtPath<CarItemData>(Paths.Cars + "/" + carId + ".asset");
                    var go = Object.Instantiate((GameObject)car.Prefab.editorAsset, Vector3.zero, Quaternion.identity);
                    preview.AddSingleGO(go);
                    var cell = Cell(i++);
                    atlas.SetPixels((int)cell.x, (int)cell.y, CellW, CellH, Render(preview, go));
                    Object.DestroyImmediate(go);
                }
                atlas.Apply();
                File.WriteAllBytes(path, atlas.EncodeToPNG());
            }
            finally
            {
                preview.camera.targetTexture = null;
                preview.Cleanup();
                Object.DestroyImmediate(atlas);
            }
        }

        static Color[] Render(PreviewRenderUtility preview, GameObject go)
        {
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var inverse = Quaternion.Inverse(rot);
            var points = new List<Vector3>();
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
                foreach (var v in filter.sharedMesh.vertices)
                    points.Add(inverse * filter.transform.TransformPoint(v));

            float tanY = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float tanX = tanY * CellW / CellH;
            int pad = Outline + Margin;
            float limY = tanY * (1f - 2f * pad / CellH);
            float limX = tanX * (1f - 2f * pad / CellW);
            float right = float.MinValue, left = float.MinValue, up = float.MinValue, down = float.MinValue;
            foreach (var p in points)
            {
                right = Mathf.Max(right, p.x - limX * p.z);
                left = Mathf.Max(left, -p.x - limX * p.z);
                up = Mathf.Max(up, p.y - limY * p.z);
                down = Mathf.Max(down, -p.y - limY * p.z);
            }
            float back = Mathf.Max((right + left) / (2f * limX), (up + down) / (2f * limY));
            var eye = rot * new Vector3((right - left) * 0.5f, (up - down) * 0.5f, -back);

            var cam = preview.camera;
            cam.transform.SetPositionAndRotation(eye, rot);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            var onBlack = Shot(preview, Color.black);
            var onWhite = Shot(preview, Color.white);

            int w = CellW * Super, h = CellH * Super;
            var solid = new bool[w * h];
            for (int k = 0; k < solid.Length; k++) solid[k] = onWhite[k].g - onBlack[k].g < 128;

            var result = new Color[CellW * CellH];
            var ring = new List<Vector2Int>();
            int radius = Outline * Super;
            for (int a = 0; a < 72; a++)
                for (int r = radius; r > 0; r -= Super * 2)
                    ring.Add(new Vector2Int(Mathf.RoundToInt(Mathf.Cos(a * 5f * Mathf.Deg2Rad) * r), Mathf.RoundToInt(Mathf.Sin(a * 5f * Mathf.Deg2Rad) * r)));
            for (int y = 0; y < CellH; y++)
                for (int x = 0; x < CellW; x++)
                {
                    var sum = Vector3.zero;
                    int hits = 0;
                    for (int sy = 0; sy < Super; sy++)
                        for (int sx = 0; sx < Super; sx++)
                        {
                            int px = x * Super + sx, py = y * Super + sy;
                            int at = py * w + px;
                            if (solid[at])
                            {
                                Color c = onBlack[at];
                                c = c.linear;
                                sum += new Vector3(c.r, c.g, c.b);
                                hits++;
                                continue;
                            }
                            foreach (var o in ring)
                            {
                                int ox = px + o.x, oy = py + o.y;
                                if (ox < 0 || oy < 0 || ox >= w || oy >= h || !solid[oy * w + ox]) continue;
                                sum += Vector3.one;
                                hits++;
                                break;
                            }
                        }
                    if (hits == 0) { result[y * CellW + x] = new Color(1f, 1f, 1f, 0f); continue; }
                    sum /= hits;
                    var mixed = new Color(sum.x, sum.y, sum.z).gamma;
                    mixed.a = hits / (float)(Super * Super);
                    result[y * CellW + x] = mixed;
                }
            return result;
        }

        static Color32[] Shot(PreviewRenderUtility preview, Color background)
        {
            int w = CellW * Super, h = CellH * Super;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = rt;
                GL.Clear(true, true, background);
                RenderTexture.active = previous;
                var cam = preview.camera;
                preview.BeginPreview(new Rect(0, 0, w, h), GUIStyle.none);
                cam.backgroundColor = background;
                cam.fieldOfView = Fov;
                cam.targetTexture = rt;
                cam.aspect = w / (float)h;
                preview.Render(true, false);
                preview.EndPreview();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                return tex.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                preview.camera.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
