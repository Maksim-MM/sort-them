using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SortThem
{
    public static class ConsoleLook
    {
        static GameConfig _cfg;
        static Light _sun;

        public static void Apply(GameConfig cfg)
        {
            if (cfg == null) return;
            _cfg = cfg;
            _sun = null;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional || light.bakingOutput.lightmapBakeType != LightmapBakeType.Realtime) continue;
                if (cfg.ConsoleSunIntensity <= 0f) { light.enabled = false; continue; }
                light.enabled = true;
                light.intensity = 0.001f;
                _sun = light;
                var toSun = -light.transform.forward;
                Shader.SetGlobalVector("_CarKeyDir", new Vector4(toSun.x, toSun.y, toSun.z, cfg.CarKeyStrength + cfg.ConsoleSunIntensity));
                light.shadows = LightShadows.Soft;
                light.cullingMask = 1 << Layers.LooseItems;
            }

            var cam = Camera.main;
            if (cam != null && cfg.ConsoleVolume != null)
            {
                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data != null) data.renderPostProcessing = true;
                var go = new GameObject("ConsoleVolume");
                var volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = cfg.ConsoleVolume;
            }

            if (cfg.ConsoleWood != null && cfg.ConsoleWood.Length > 0)
            {
                var host = new GameObject("ConsoleWood").AddComponent<WoodHost>();
                host.StartCoroutine(ApplyWood(cfg.ConsoleWood));
            }

            if (cfg.ConsoleFogDensity > 0f)
            {
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = cfg.ConsoleFogColor;
                RenderSettings.fogDensity = cfg.ConsoleFogDensity;
                RenderSettings.fog = true;
            }

            ApplyMode();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= RestoreInEditor;
            UnityEditor.EditorApplication.playModeStateChanged += RestoreInEditor;
#endif
        }

#if UNITY_EDITOR
        static void RestoreInEditor(UnityEditor.PlayModeStateChange state)
        {
            if (state != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            ApplyMode(1);
            _cfg = null;
            UnityEditor.EditorApplication.playModeStateChanged -= RestoreInEditor;
        }
#endif

        public static void ApplyMode()
        {
            if (_cfg == null) return;
            Settings.EnsureLoaded();
            ApplyMode(Settings.Graphics);
        }

        static void ApplyMode(int mode)
        {
            if (_cfg == null) return;
            if (_sun != null) _sun.shadows = mode == 0 ? LightShadows.None : LightShadows.Soft;
            var data = _cfg.ConsoleRendererData;
            if (data == null) return;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (var feature in data.rendererFeatures)
            {
                if (feature == null || !feature.GetType().Name.Contains("AmbientOcclusion")) continue;
                feature.SetActive(mode != 0);
                var settings = feature.GetType().GetField("m_Settings", flags)?.GetValue(feature);
                var down = settings?.GetType().GetField("Downsample", flags);
                if (down == null) continue;
                down.SetValue(settings, mode != 2);
                feature.Create();
            }
            data.SetDirty();
        }

        sealed class WoodHost : MonoBehaviour { }

        static AsyncOperationHandle<Texture2D> LoadMap(AssetReferenceTexture2D map) =>
            map.OperationHandle.IsValid() ? map.OperationHandle.Convert<Texture2D>() : map.LoadAssetAsync<Texture2D>();

        static IEnumerator ApplyWood(ConsoleWoodMap[] maps)
        {
            var copies = new Dictionary<Material, Material>();
            foreach (var map in maps)
            {
                if (map == null || map.Material == null || map.Normal == null || map.MetallicSmooth == null) continue;
                var n = LoadMap(map.Normal);
                var ms = LoadMap(map.MetallicSmooth);
                yield return n;
                yield return ms;
                if (n.Result == null || ms.Result == null) { Debug.LogWarning("ConsoleLook: wood maps failed for " + map.Material.name); continue; }
                var m = new Material(map.Material) { name = map.Material.name + "_Console" };
                m.SetTexture("_BumpMap", n.Result);
                m.SetFloat("_BumpScale", map.BumpScale);
                m.SetTexture("_MetallicGlossMap", ms.Result);
                m.SetFloat("_Smoothness", map.SmoothnessScale);
                if (!map.EnvironmentReflections)
                {
                    m.SetFloat("_EnvironmentReflections", 0f);
                    m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                }
                m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.EnableKeyword("_NORMALMAP");
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                copies[map.Material] = m;
            }
            if (copies.Count == 0) yield break;
            int swapped = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && copies.TryGetValue(mats[i], out var c)) { mats[i] = c; changed = true; }
                if (changed) { r.sharedMaterials = mats; swapped++; }
            }
            Debug.Log("ConsoleLook: wood maps applied to " + swapped + " renderers");
        }
    }
}
