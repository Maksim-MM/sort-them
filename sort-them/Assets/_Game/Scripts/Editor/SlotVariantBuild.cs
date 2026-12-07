using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortThem.Editor
{
    public class SlotVariantBuild : IProcessSceneWithReport
    {
        const string MenuPath = "SortThem/Play With Slot Machine (PS4, PS5)";

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            var platform = report.summary.platform;
            bool reels = platform == BuildTarget.PS4 || platform == BuildTarget.PS5;
            var stale = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var machine in root.GetComponentsInChildren<SlotMachine>(true))
                    if (machine.Reels != reels) stale.Add(machine.gameObject); else machine.gameObject.SetActive(true);
            foreach (var go in stale) Object.DestroyImmediate(go);
        }

        [MenuItem(MenuPath)]
        static void Toggle() => EditorPrefs.SetBool(SlotVariant.EditorKey, !SlotVariant.Reels);

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, SlotVariant.Reels);
            return !EditorApplication.isPlaying;
        }
    }
}
