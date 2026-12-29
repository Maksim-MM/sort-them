using System;
using UnityEngine;

namespace SortThem
{
    public class CarPrefabSet : ScriptableObject
    {
        public const string Address = "CarPrefabSet";

        public string[] Guids = Array.Empty<string>();
        public GameObject[] Prefabs = Array.Empty<GameObject>();
    }
}
