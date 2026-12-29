using UnityEngine;
using UnityEngine.Rendering;

namespace SortThem
{
    [ExecuteAlways]
    public class PackedCar : MonoBehaviour
    {
        const float MaxLength = 0.39f;

        public CarItemData Car;
        public float Floor;

        GameObject _view;

        void OnEnable() => Show();

        void OnDisable()
        {
            if (_view == null) return;
            if (Application.isPlaying) Destroy(_view);
            else DestroyImmediate(_view);
            _view = null;
        }

        void Update()
        {
            if (_view == null) Show();
        }

        public void Show()
        {
            if (_view != null) return;
            var prefab = CarAssets.Prefab(Car);
            if (prefab == null) return;
            var source = prefab.GetComponentInChildren<MeshRenderer>();
            var car = prefab.GetComponent<CarInstance>();
            if (source == null || car == null || car.Lods == null || car.Lods.Length == 0) return;
            var mesh = car.Lods[Mathf.Min(1, car.Lods.Length - 1)];
            var bounds = mesh.bounds;
            float scale = Mathf.Min(1f, MaxLength / bounds.size.z);

            _view = new GameObject("PackedCarView") { hideFlags = HideFlags.HideAndDontSave };
            var t = _view.transform;
            t.SetParent(transform, false);
            t.localRotation = Quaternion.Euler(0f, 90f, 0f);
            t.localScale = Vector3.one * scale;
            t.localPosition = new Vector3(0f, Floor - bounds.min.y * scale, 0f) - t.localRotation * new Vector3(bounds.center.x, 0f, bounds.center.z) * scale;
            _view.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = _view.AddComponent<MeshRenderer>();
            mr.sharedMaterial = source.sharedMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
        }
    }
}
