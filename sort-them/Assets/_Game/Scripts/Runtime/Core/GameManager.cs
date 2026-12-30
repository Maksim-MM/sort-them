using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;

namespace SortThem
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public GameConfig Config;
        public EconomyConfig EconomyConfig;
        public CarCatalog Catalog;
        public LevelLayoutData Layout;
        public UpgradeData[] UpgradeAssets = Array.Empty<UpgradeData>();
        public InputActionAsset InputAsset;
        public Transform CarsRoot;
        public PlayerController Player;
        public Inventory Inventory;
        public Scatterer Scatterer;
        public bool DisableSave;

        public EconomyService Economy { get; private set; }
        public UpgradeService Upgrades { get; private set; }
        public SaveService Save { get; private set; }
        public MusicPlayer Music { get; private set; }

        public readonly List<CarInstance> Cars = new List<CarInstance>();
        public readonly List<ShelfController> Shelves = new List<ShelfController>();
        public readonly HashSet<int> GiftClaimed = new HashSet<int>();
        public readonly List<RackController> Racks = new List<RackController>();
        public readonly List<Collectible> Collectibles = new List<Collectible>();
        public readonly List<Bomb> Bombs = new List<Bomb>();
        readonly System.Random _bombRng = new System.Random();
        public Bomb HeldBomb { get; private set; }
        public bool BombInHands => HeldBomb != null && Platform.Portrait;
        public int PendingBombs => Bombs.Count;
        public int BombsDrawn;
        public int BombsLeft => Config.BombPrefab != null ? Mathf.Max(0, Config.CapsuleBombs - BombsDrawn) : 0;

        public int PlacedValid { get; private set; }
        public int TotalCars { get; private set; }
        public int ClosedShelves { get; private set; }
        public int TotalShelves { get; private set; }
        public long CollectiblesMask { get; private set; }
        public int BlueprintsMask { get; private set; }
        public int Crates { get; private set; }
        public readonly Dictionary<string, int> SpecialLevels = new Dictionary<string, int>();
        bool _completeAnnounced;
        public bool RegisterPaid { get; set; }
        public bool TutorialDone { get; set; }
        public int RefundSpins { get; set; }
        public bool MovePending { get; set; }
        int _registerClicks;
        public int CollectiblesFound
        {
            get { int n = 0; long m = CollectiblesMask; while (m != 0) { n += (int)(m & 1); m >>= 1; } return n; }
        }
        public bool Ready { get; private set; }
        Vector3 EyePosition => Player == null ? Vector3.zero : Player.CameraPivot != null ? Player.CameraPivot.position : Player.transform.position;
        public bool GameComplete => TotalShelves > 0 && ClosedShelves >= TotalShelves;
        bool _uiBlocking;
        int _uiReleaseFrame = -1;
        public bool UiBlocking
        {
            get => _uiBlocking || Time.frameCount <= _uiReleaseFrame;
            set
            {
                if (_uiBlocking && !value) _uiReleaseFrame = Time.frameCount + 1;
                _uiBlocking = value;
                GameInput.SetGameplayActive(!value);
            }
        }

        public event Action StatsChanged;
        public event Action<ShelfController> ShelfClosed;

        float _activationTimer;

        void Awake()
        {
            I = this;
            Economy = new EconomyService(EconomyConfig);
            Upgrades = new UpgradeService(UpgradeAssets, Economy);
            Save = new SaveService(this, DisableSave ? new NullSaveStorage() : new UpscaleSaveStorage());
            ApplyPlatformSettings();
        }

        void ApplyPlatformSettings()
        {
            if (Platform.LowPower)
            {
                Time.fixedDeltaTime = Config.MobileFixedStep;
                Time.maximumDeltaTime = Config.MobileMaxStep;
                UnityEngine.Physics.defaultSolverIterations = Config.MobileSolverIterations;
            }
            else Time.maximumDeltaTime = Config.DesktopMaxStep;
            ApplyCarLook();
            if (Platform.HighEnd) ConsoleLook.Apply(Config);
            var cam = Camera.main;
            if (cam != null && Config.NoDistanceSort) cam.opaqueSortMode = UnityEngine.Rendering.OpaqueSortMode.NoDistanceSort;
        }

        void ApplyCarLook()
        {
            var dir = Config.CarKeyDirection.sqrMagnitude > 0f ? Config.CarKeyDirection.normalized : Vector3.up;
            Shader.SetGlobalVector("_CarKeyDir", new Vector4(dir.x, dir.y, dir.z, Config.CarKeyStrength));
            var under = Config.CarUndersideColor.linear;
            Shader.SetGlobalVector("_CarDarkLift", new Vector4(under.r, under.g, under.b, 1f));
            var wheel = Config.CarWheelColor.linear;
            Shader.SetGlobalVector("_CarWheelLift", new Vector4(wheel.r, wheel.g, wheel.b, 1f));
            Shader.SetGlobalVector("_CarPileAO", new Vector4(Config.CarPileShadeFloor, 1f / Mathf.Max(0.01f, Config.CarPileShadeHeight), Config.CarPileShadeStrength, 0f));
            Shader.SetGlobalFloat("_CarShadowAmbient", Config.CarShadowAmbient);
        }

        void OnDestroy()
        {
            HallMove.EndSteps();
            PileOcclusion.Shutdown();
            FrozenCarBatch.Shutdown();
            if (I == this) I = null;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        IEnumerator Start()
        {
            Shelves.Clear();
            Shelves.AddRange(FindObjectsByType<ShelfController>(FindObjectsSortMode.None));
            Shelves.Sort((a, b) => a.ShelfId.CompareTo(b.ShelfId));
            Racks.Clear();
            Racks.AddRange(FindObjectsByType<RackController>(FindObjectsSortMode.None));
            TotalShelves = Shelves.Count;

#if UNITY_PS4 || UNITY_PS5 || UNITY_GAMECORE || UNITY_XBOXONE || UNITY_SWITCH
            float waitStart = Time.realtimeSinceStartup;
            while (!SavesReady.IsReady)
            {
                if (Time.realtimeSinceStartup - waitStart > 10f)
                {
                    Debug.LogWarning("SortThem: SDK saves not ready, still waiting");
                    waitStart = Time.realtimeSinceStartup;
                }
                yield return null;
            }
#else
            yield return Platform.WaitUntil(() => SavesReady.IsReady, 10f);
            if (!SavesReady.IsReady) Debug.LogWarning("SortThem: SDK saves not ready, falling back to PlayerPrefs");
#endif
            Settings.Load();

            yield return InitLocalization();
            foreach (var rack in Racks) rack.RefreshSign();
            foreach (var shelf in Shelves) if (shelf.Tag != null) shelf.Tag.Refresh(shelf);

            CarAssets.Preload(Layout != null ? Layout.Catalog : null);
            while (CarAssets.Total > 0 && !CarAssets.IsReady) yield return null;
            yield return CarSpawner.SpawnFromLayout(Layout, CarsRoot, Cars, Config.SpawnPerFrame);
            TotalCars = Cars.Count;
            SpawnCollectibles();
            SettleCollectibles();

            Music = gameObject.AddComponent<MusicPlayer>();
            Music.AutoAdvance = Platform.IsWeb;
            Music.Play(Config.MusicTracks, Platform.IsWeb ? (Settings.MusicTrack + 1) % Mathf.Max(1, Config.MusicTracks.Length) : Settings.MusicTrack);
            bool loaded = Save.Load();
            if (!loaded) MovePending = false;
            Shuffling = MovePending;
            if (Platform.IsWeb) Settings.SetMusicTrack(Music.Current);
            Debug.Log(loaded ? "SortThem: save loaded" : "SortThem: new game");
            if (loaded) SettleCollectibles();
            RecountStats();
            _completeAnnounced = GameComplete;
            CarProbeLight.ApplyAll(Cars);
            Ready = true;
            Trophies.Evaluate(this);
            if (GameComplete) Activities.GameCompleted();
            Platform.RaiseGameReady();
            PileOcclusion.Init(Cars, Config);
            if (Config.FrozenBatchMobile && Platform.IsMobile) FrozenCarBatch.Init(Cars, Config.ChunkShader, Config.ChunkDistance, EyePosition);
            StatsChanged?.Invoke();
        }

        IEnumerator InitLocalization()
        {
            if (!LocalizationSettings.HasSettings)
            {
                Loc.Ready = false;
                yield break;
            }
            yield return Platform.WaitUntil(() => LocalizationSettings.InitializationOperation.IsDone, 10f);
            var op = LocalizationSettings.InitializationOperation;
            bool ready = op.IsDone && op.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded;
            if (ready)
            {
                Settings.EnsureLoaded();
                if (!string.IsNullOrEmpty(Settings.Locale))
                {
                    var saved = LocalizationSettings.AvailableLocales.GetLocale(Settings.Locale);
                    if (saved != null && LocalizationSettings.SelectedLocale != saved) LocalizationSettings.SelectedLocale = saved;
                }
                yield return WaitTable();
                Fonts.Apply(LocalizationSettings.SelectedLocale?.Identifier.Code);
                LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
                LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            }
            Loc.Ready = ready;
            if (!ready) Debug.LogWarning("SortThem: localization not ready, using dev names");
        }

        static IEnumerator WaitTable()
        {
            var op = LocalizationSettings.StringDatabase.GetTableAsync(Loc.Table);
            yield return Platform.WaitUntil(() => op.IsDone, 5f);
        }

        IEnumerator RefreshLocalization()
        {
            yield return WaitTable();
            Fonts.Apply(LocalizationSettings.SelectedLocale?.Identifier.Code);
            Loc.NotifyChanged();
        }

        void OnLocaleChanged(UnityEngine.Localization.Locale locale) => StartCoroutine(RefreshLocalization());

        void Update()
        {
            GameInput.Tick();
            Rumble.Tick();
            if (!Ready) return;
            _activationTimer -= Time.deltaTime;
            if (_activationTimer <= 0f)
            {
                _activationTimer = Config.ActivationUpdateInterval;
                if (Player != null && !Shuffling) PhysicsActivation.Tick(Cars, Player.transform.position, Platform.LowPower ? Config.MobileActivationRadius : Config.ActivationRadius, Config.FreezeSpeed, Config.FreezeDelay, 3, Time.frameCount);
                if (Player != null && !Shuffling) PhysicsActivation.Tick(Collectibles, Player.transform.position, Platform.LowPower ? Config.MobileActivationRadius : Config.ActivationRadius, Config.FreezeSpeed, Config.FreezeDelay);
            }
            Save.Tick(Time.deltaTime);
            Trophies.Tick();
            PileOcclusion.Tick();
            CarProbeLight.Tick(Cars, 3, Time.frameCount);
            FrozenCarBatch.Tick(Cars, Shuffling, EyePosition, Time.frameCount);
            if (Player != null) CarLod.Tick(Cars, Player.CameraPivot != null ? Player.CameraPivot.position : Player.transform.position, Platform.LowPower ? Config.LodDistancesMobile : Config.LodDistancesDesktop, 3, Time.frameCount);
#if UNITY_EDITOR || DEVELOPMENT_BUILD || SORTTHEM_CHEATS
            if (UiRoot.I != null && UiRoot.I.SettingsOpen && Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame) Economy.Add(1000f);
            if (UiRoot.I != null && UiRoot.I.SettingsOpen && Gamepad.current != null && Gamepad.current.leftStickButton.wasPressedThisFrame)
            {
                PlayerAbilities.InstantCooldown = !PlayerAbilities.InstantCooldown;
                Messages.Show("Cheat: instant cooldown " + (PlayerAbilities.InstantCooldown ? "ON" : "OFF"));
            }
            if (!UiBlocking && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) Economy.Add(1000f);
#endif
        }

        public void OnShelfChanged(ShelfController shelf)
        {
            RecountStats();
            if (shelf != null && shelf.Locked) RefreshSpecialViews(shelf);
        }

        public void OnShelfClosed(ShelfController shelf)
        {
            RecountStats();
            ShelfClosed?.Invoke(shelf);
            if (!Ready) return;
            Analytics.Track("shelf_completed", new Dictionary<string, object> { { "shelf_id", shelf.ShelfId }, { "closed", ClosedShelves }, { "total", TotalShelves }, { "seconds_played", Analytics.SecondsPlayed }, { "balance", Mathf.RoundToInt(Economy.Balance) } });
            Save.SaveNow("shelf closed");
            Trophies.Shelves(ClosedShelves, TotalShelves);
            if (GameComplete) Activities.GameCompleted();
            if (GameComplete && !_completeAnnounced)
            {
                _completeAnnounced = true;
                Messages.Show(Loc.Get("msg.game_complete", "Все полки закрыты. Склад в полном порядке!"));
                Rumble.ShelfComplete();
                LightBar.ShelfComplete();
            }
        }

        void RefreshSpecialViews(ShelfController shelf)
        {
            if (Catalog == null) return;
            for (int i = 0; i < shelf.Capacity; i++)
            {
                var car = shelf.GetSlot(i);
                if (car == null) continue;
                var data = Catalog.SpecialFor(car.Data);
                if (data == null) continue;
                var view = car.GetComponent<SpecialCarView>();
                if (view == null) view = car.gameObject.AddComponent<SpecialCarView>();
                view.Show(data, SpecialLevel(car.Data));
            }
        }

        public int SpecialLevel(CarItemData car) => car != null && car.CarID != null && SpecialLevels.TryGetValue(car.CarID, out var level) ? level : 0;

        public void SetSpecialLevel(CarItemData car, int level)
        {
            if (car == null || car.CarID == null) return;
            SpecialLevels[car.CarID] = Mathf.Max(0, level);
        }

        public bool CanUpgradeSpecial(CarInstance car)
        {
            var data = Catalog != null && car != null ? Catalog.SpecialFor(car.Data) : null;
            return data != null && Crates > 0 && SpecialLevel(car.Data) < data.MaxLevel;
        }

        public bool UpgradeSpecial(CarInstance car, List<GameObject> newParts)
        {
            if (!CanUpgradeSpecial(car)) return false;
            Crates--;
            SetSpecialLevel(car.Data, SpecialLevel(car.Data) + 1);
            var view = car.GetComponent<SpecialCarView>();
            if (view != null) { view.Level = SpecialLevel(car.Data); view.Rebuild(newParts); }
            StatsChanged?.Invoke();
            if (Ready) Save.SaveNow("upgrade");
            Trophies.Specials(this);
            return true;
        }

        public void SetCrates(int count)
        {
            Crates = Mathf.Max(0, count);
            StatsChanged?.Invoke();
        }

        public void AddCrates(int count) => SetCrates(Crates + count);

        void SpawnCollectibles()
        {
            Collectibles.Clear();
            if (Layout == null || Layout.CollectiblePrefab == null) return;
            for (int i = 0; i < Layout.Collectibles.Length && i < 64; i++)
            {
                var e = Layout.Collectibles[i];
                var go = Instantiate(Layout.CollectiblePrefab, e.Position, e.Rotation, CarsRoot);
                go.name = "Collectible_" + i;
                var c = go.GetComponent<Collectible>();
                if (c == null) c = go.AddComponent<Collectible>();
                c.Index = i;
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
                c.Body = rb;
                Collectibles.Add(c);
            }
        }

        public void WakeCollectiblesNear(Vector3 position, float radius = 1f)
        {
            if (!Ready || Shuffling) return;
            float r2 = radius * radius;
            foreach (var c in Collectibles)
            {
                if (c == null || c.Body == null || !c.gameObject.activeSelf) continue;
                if ((c.transform.position - position).sqrMagnitude > r2) continue;
                c.CalmSince = -1f;
                if (c.Body.isKinematic) c.Body.isKinematic = false;
                c.Body.WakeUp();
            }
        }

        IEnumerator SettleCollectiblesLater()
        {
            yield return new WaitForSeconds(1f);
            SettleCollectibles();
            yield return new WaitForSeconds(2f);
            SettleCollectibles();
        }

        void SettleCollectibles()
        {
            Physics.SyncTransforms();
            foreach (var c in Collectibles)
            {
                if (c == null || !c.gameObject.activeSelf) continue;
                var col = c.GetComponent<BoxCollider>();
                if (col == null) continue;
                var t = c.transform;
                var half = Vector3.Scale(col.size, t.lossyScale) * 0.45f;
                for (int pass = 0; pass < 4; pass++)
                {
                    var center = t.TransformPoint(col.center);
                    bool resting = false, pushed = false;
                    foreach (var o in Physics.OverlapBox(center, half, t.rotation, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (o == col || o.transform.IsChildOf(t)) continue;
                        if (o.GetComponentInParent<RackController>() == null) { resting = true; break; }
                        if (Physics.ComputePenetration(col, t.position, t.rotation, o, o.transform.position, o.transform.rotation, out var dir, out float dist))
                        {
                            dir.y = 0f;
                            if (dir.sqrMagnitude > 1e-6f) { t.position += dir.normalized * (dist + 0.01f); pushed = true; break; }
                        }
                    }
                    if (resting) break;
                    if (pushed) { Physics.SyncTransforms(); continue; }
                    float best = float.MaxValue;
                    foreach (var h in Physics.BoxCastAll(center, half, Vector3.down, t.rotation, 6f, ~0, QueryTriggerInteraction.Ignore))
                        if (h.collider != col && !h.transform.IsChildOf(t) && h.collider.GetComponentInParent<RackController>() == null && h.distance < best) best = h.distance;
                    if (best == float.MaxValue || best < 0.01f) break;
                    t.position += Vector3.down * (best - 0.005f);
                    Physics.SyncTransforms();
                }
            }
        }

        public void ApplyBlueprintsMask(int mask)
        {
            BlueprintsMask = mask;
        }

        public bool HasBlueprint(int index) => index >= 0 && index < 31 && (BlueprintsMask & (1 << index)) != 0;

        public void UnlockBlueprint(int index)
        {
            if (index < 0 || index >= 31 || HasBlueprint(index)) return;
            BlueprintsMask |= 1 << index;
            if (Ready) Save.SaveNow("blueprint unlocked");
        }

        public void ApplyCollectiblesMask(long mask)
        {
            CollectiblesMask = mask;
            foreach (var c in Collectibles)
            {
                bool found = (mask & (1L << c.Index)) != 0;
                if (c.gameObject.activeSelf == found) c.gameObject.SetActive(!found);
            }
            StatsChanged?.Invoke();
        }

        public void Collect(Collectible c)
        {
            if (c == null || (CollectiblesMask & (1L << c.Index)) != 0) return;
            CollectiblesMask |= 1L << c.Index;
            Crates++;
            Sfx.Play(Config.CollectibleClip, c.transform.position);
            c.gameObject.SetActive(false);
            Messages.Show(Loc.Get("msg.crate_found", "Ящик запчастей: +1"));
            StatsChanged?.Invoke();
            if (Ready) Save.SaveNow("collectible");
        }

        public void ClickRegister(CashRegister register)
        {
            if (register == null) return;
            var pos = register.transform.position;
            if (RegisterPaid) return;
            _registerClicks++;
            if (_registerClicks < Config.RegisterClicksRequired)
            {
                Sfx.Play(Config.RegisterClickClip, pos);
                return;
            }
            RegisterPaid = true;
            _registerClicks = 0;
            Economy.Add(Config.RegisterPayout);
            Sfx.Play(Config.RegisterPayClip, pos);
            Messages.Show(string.Format(Loc.Get("msg.register_paid", "Касса: +${0}"), Config.RegisterPayout));
        }

        public void ResetRegisterClicks() => _registerClicks = 0;

        public Bomb SpawnBomb(bool announce = true)
        {
            if (Config.BombPrefab == null) return null;
            var go = Instantiate(Config.BombPrefab, CarsRoot);
            go.name = "Bomb";
            var bomb = go.GetComponent<Bomb>();
            if (bomb == null) bomb = go.AddComponent<Bomb>();
            PileDrop.DropBody(bomb.Body, Config, PileDrop.PickZone(Config, _bombRng), _bombRng);
            Bombs.Add(bomb);
            if (announce) Messages.Show(Loc.Get("msg.bomb_spawned", "Из автомата выпала бомба, ищи в куче"));
            return bomb;
        }

        public void SpawnBombs(int count)
        {
            for (int i = 0; i < count; i++) SpawnBomb(false);
        }

        public void PickBomb(Bomb bomb, Transform hand)
        {
            if (bomb == null || bomb.Held || HeldBomb != null) return;
            HeldBomb = bomb;
            bomb.Hold(hand, Config.BombHandPosition, Quaternion.Euler(Config.BombHandEuler));
            bomb.Ignite(Config.BombFuseTime, Config.BombFuseClip);
            Sfx.Play(Config.PickupClip, hand.position);
        }

        public void ThrowBomb(Vector3 origin, Quaternion rotation, Vector3 velocity)
        {
            if (HeldBomb == null) return;
            var bomb = HeldBomb;
            HeldBomb = null;
            bomb.Release(CarsRoot, origin, rotation, velocity);
            Sfx.Play(Config.ThrowClip, origin);
        }

        public void ExplodeBomb(Bomb bomb)
        {
            if (bomb == null) return;
            Vector3 pos = bomb.transform.position;
            float mult = bomb.Held ? Config.BombHandMultiplier : 1f;
            if (bomb == HeldBomb) HeldBomb = null;
            Bombs.Remove(bomb);
            float radius = Config.BombRadius, r2 = radius * radius;
            var hit = new List<(CarInstance car, Vector3 from)>();
            foreach (var car in Cars)
            {
                if (car.State != CarState.Loose || !car.gameObject.activeSelf) continue;
                if ((car.transform.position - pos).sqrMagnitude > r2) continue;
                car.Unfreeze();
                car.Body.AddExplosionForce(Config.BombForce * mult, pos, radius, Config.BombUpwardModifier, ForceMode.VelocityChange);
                hit.Add((car, car.transform.position));
            }
            if (Config.BombCarReward > 0 && hit.Count > 0) StartCoroutine(BombPayout(hit));
            Sfx.Play(Config.BombExplodeClip, pos);
            StartCoroutine(BombFlash(pos, radius * mult));
            Destroy(bomb.gameObject);
        }

        IEnumerator BombPayout(List<(CarInstance car, Vector3 from)> hit)
        {
            float move2 = Config.BombRewardMove * Config.BombRewardMove;
            var due = new Queue<Vector3>();
            int total = 0;
            float nextPop = 0f;
            for (float t = 0f; (t < Config.BombRewardWindow && hit.Count > 0) || due.Count > 0; t += Time.deltaTime)
            {
                if (t < Config.BombRewardWindow)
                    for (int i = hit.Count - 1; i >= 0; i--)
                    {
                        var (car, from) = hit[i];
                        if (car == null || car.State != CarState.Loose) { hit.RemoveAt(i); continue; }
                        var p = car.transform.position;
                        if ((p - from).sqrMagnitude < move2) continue;
                        hit.RemoveAt(i);
                        due.Enqueue(p);
                    }
                if (due.Count > 0 && t >= nextPop)
                {
                    var p = due.Dequeue();
                    nextPop = t + 0.07f;
                    total += Config.BombCarReward;
                    Economy.Add(Config.BombCarReward);
                    if (UiRoot.I != null) UiRoot.I.Pop(p, "+$" + Config.BombCarReward);
                    Sfx.Play(Config.CapsuleCoinClip, p, 0.5f, 1f + Mathf.Min(1f, total * 0.03f));
                }
                yield return null;
            }
            if (total <= 0) yield break;
            Messages.Show(string.Format(Loc.Get("msg.bomb_bonus", "Бонус за взрыв: +${0}"), total));
            if (Save != null) Save.SaveNow("bomb bonus");
        }

        IEnumerator BombFlash(Vector3 pos, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BombFlash";
            Destroy(go.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.color = new Color(1f, 0.85f, 0.45f, 1f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            const float duration = 0.2f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, radius * 2f, t / duration);
                yield return null;
            }
            Destroy(mat);
            Destroy(go);
        }

        public void RecountStats()
        {
            int placed = 0, closed = 0;
            foreach (var s in Shelves)
            {
                if (s.IsValid) placed += s.Count;
                if (s.IsClosed) closed++;
            }
            PlacedValid = placed;
            ClosedShelves = closed;
            if (Ready) Trophies.Cars(PlacedValid);
            StatsChanged?.Invoke();
        }

        public bool Shuffling { get; private set; }
        LevelLayoutData.Entry[] _pilePoses;

        public IEnumerator ShuffleLoose()
        {
            if (Shuffling || !Ready) yield break;
            Shuffling = true;
            try
            {
                var loose = new List<CarInstance>();
                foreach (var car in Cars)
                    if (car.State == CarState.Loose && car.gameObject.activeSelf && !car.Levitating) loose.Add(car);
                var rng = new System.Random(Environment.TickCount);
                for (int i = loose.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (loose[i], loose[j]) = (loose[j], loose[i]); }

                foreach (var c in Collectibles) if (c != null && c.Body != null) { c.Body.isKinematic = true; c.CalmSince = -1f; }

                var poses = PilePoses();
                for (int i = 0; i < loose.Count; i++)
                {
                    if (i < poses.Length) loose[i].SetLoose(poses[i].Position, poses[i].Rotation, true);
                    else loose[i].SetLoose(Config.UnstuckCenter + new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble(), (float)rng.NextDouble() * 2f - 1f), UnityEngine.Random.rotation, false);
                }
                foreach (var bomb in Bombs) if (bomb != null && !bomb.Held) PileDrop.DropBody(bomb.Body, Config, PileDrop.PickZone(Config, rng), rng);
                SettleCollectibles();
            }
            finally
            {
                Shuffling = false;
            }
            StartCoroutine(SettleCollectiblesLater());
        }

        public IEnumerator MoveToNewHall(Action<float> progress)
        {
            foreach (var bomb in Bombs) if (bomb != null) bomb.gameObject.SetActive(false);
            yield return HallMove.Settle(Cars, Config, progress);
            foreach (var c in Collectibles) if (c != null && c.Body != null && c.gameObject.activeSelf) c.Body.isKinematic = false;
            yield return HallMove.Wave(Cars, Config, Player != null ? Player.transform.position : Vector3.zero, progress);
            foreach (var c in Collectibles) if (c != null && c.Body != null) { c.Body.isKinematic = true; c.CalmSince = -1f; }
            UnstuckCars();
            var rng = new System.Random(Environment.TickCount);
            foreach (var bomb in Bombs)
            {
                if (bomb == null) continue;
                bomb.gameObject.SetActive(true);
                PileDrop.DropBody(bomb.Body, Config, PileDrop.PickZone(Config, rng), rng);
            }
            SettleCollectibles();
            CarProbeLight.ApplyAll(Cars);
            Shuffling = false;
            MovePending = false;
            Save.SaveNow("new hall", true);
            Debug.Log("SortThem: moved to the new hall, cars " + HallMove.Moved + ", dropped " + HallMove.Dropped + ", relocated " + HallMove.Relocated + ", steps " + HallMove.Steps + ", left " + HallMove.Left + ", seconds " + HallMove.Seconds.ToString("0.0"));
            StartCoroutine(SettleCollectiblesLater());
        }

        public IEnumerator AbortMove()
        {
            Debug.LogWarning("SortThem: moving to the new hall failed, using the baked pile");
            HallMove.EndSteps();
            foreach (var car in Cars) if (car.Col != null) car.Col.enabled = true;
            foreach (var bomb in Bombs) if (bomb != null) bomb.gameObject.SetActive(true);
            Shuffling = false;
            yield return ShuffleLoose();
            MovePending = false;
            Save.SaveNow("new hall", true);
        }

        LevelLayoutData.Entry[] PilePoses()
        {
            if (_pilePoses == null)
            {
                _pilePoses = Layout != null ? (LevelLayoutData.Entry[])Layout.Instances.Clone() : Array.Empty<LevelLayoutData.Entry>();
                Array.Sort(_pilePoses, (a, b) => a.Position.y.CompareTo(b.Position.y));
            }
            return _pilePoses;
        }

        public int UnstuckCars()
        {
            int moved = 0;
            var half = Config.LevelHalfExtents;
            foreach (var car in Cars)
            {
                if (car.State != CarState.Loose) continue;
                var p = car.transform.position;
                bool outside = p.y < Config.FloorY - 0.5f || Mathf.Abs(p.x) > half.x || Mathf.Abs(p.z) > half.z || p.y > Config.FloorY + half.y * 2f || !HallMove.Inside(p);
                if (!outside) continue;
                var target = Config.UnstuckCenter + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), UnityEngine.Random.Range(0f, 1f), UnityEngine.Random.Range(-1.5f, 1.5f));
                car.SetLoose(target, UnityEngine.Random.rotation, false);
                moved++;
            }
            return moved;
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && Ready) Save.SaveNow("focus lost", true);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Ready) Save.SaveNow("pause", true);
        }

        void OnApplicationQuit()
        {
            if (Ready) Save.SaveNow("quit", true);
        }
    }
}
