using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Rendering;

namespace SortThem
{
    [System.Serializable]
    public class ConsoleWoodMap
    {
        public Material Material;
        public AssetReferenceTexture2D Normal;
        public AssetReferenceTexture2D MetallicSmooth;
        public float BumpScale = 1.3f;
        public float SmoothnessScale = 1f;
        public bool EnvironmentReflections = true;
    }

    [CreateAssetMenu(menuName = "SortThem/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Player")]
        public float WalkSpeed = 3f;
        public float SprintSpeed = 5.25f;
        public float CrouchSpeed = 2f;
        public float JumpHeight = 1f;
        public float Gravity = -20f;
        public float MouseSensitivity = 0.12f;
        public float GamepadLookSpeed = 180f;
        public float StandHeight = 1.8f;
        public float PlayerRadius = 0.45f;
        public float CameraHeightSmoothTime = 0.12f;
        public float CrouchHeight = 1.0f;
        public float CrouchDownTime = 0.2f;
        public float CrouchUpTime = 0.3f;
        public float CrouchDip = 0.04f;
        public float CrouchTilt = 1.5f;

        [Header("Interaction")]
        public float BaseInteractRange = 2.2f;
        public float BaseThrowDistance = 1.5f;
        public float ThrowArc = 0.4f;
        public int BaseInventoryCapacity = 5;
        public int SlotSpinCost = 50;
        public int RegisterClicksRequired = 10;
        public float RegisterPayout = 10f;
        public float BounceSpeed = 3f;
        public float MagnetDuration = 0.25f;
        public float PlaceFlightDuration = 0.3f;
        public float PopScale = 1.15f;
        public float PopDuration = 0.25f;
        public AudioClip ShelfCompleteClip;
        public AudioClip CollectibleClip;
        public AudioClip SpecialUpgradeClip;
        public AudioClip PlaceClip;
        public AudioClip BounceClip;
        public AudioClip ThrowClip;
        public AudioClip PickupClip;
        public AudioClip AbilityClip;
        public AudioClip AbilityNotReadyClip;
        public AudioClip AbilityReadyClip;
        public AudioClip PurchaseClip;
        public AudioClip SlotLeverClip;
        public AudioClip SlotReelClip;
        public AudioClip SlotSpinClip;
        public AudioClip SlotWinClip;
        public AudioClip CapsuleCoinClip;
        public AudioClip CapsuleCrankClip;
        public AudioClip CapsuleRattleClip;
        public AudioClip CapsuleDropClip;
        public AudioClip RegisterClickClip;
        public AudioClip RegisterPayClip;
        public AudioClip UiMoveClip;
        public AudioClip UiClickClip;
        public AudioClip FootstepWalkClip;
        public AudioClip FootstepRunClip;
        public AudioClip CrouchDownClip;
        public AudioClip CrouchUpClip;
        public AudioClip[] FootstepWalkClips = System.Array.Empty<AudioClip>();
        public AudioClip[] FootstepRunClips = System.Array.Empty<AudioClip>();
        public AudioClip[] AbilityClips = System.Array.Empty<AudioClip>();
        public float FootstepWalkInterval = 0.667f;
        public float FootstepRunInterval = 0.44f;
        public float SprintFovBoost = 8f;
        public float TouchLookSpeed = 160f;
        public float FovSmoothTime = 0.2f;
        public AssetReferenceT<AudioClip>[] MusicTracks = System.Array.Empty<AssetReferenceT<AudioClip>>();

        [Header("Abilities")]
        public float RackHighlightCooldown = 60f;
        public float RackHighlightDuration = 30f;
        public float AutoCollectRadius = 8f;
        public float AutoCollectCooldown = 60f;
        public float AutoCollectDuration = 10f;
        public float AutoCollectInterval = 0.35f;
        public float AutoCollectFlightTime = 0.4f;
        public float AutoCollectTurnTime = 0.3f;
        public float ScrollThreshold = 2f;
        public float ScrollNotchThreshold = 0.9f;
        public float ScrollMinInterval = 0.15f;
        public float ScrollIdleReset = 0.25f;
        public float FindCooldown = 60f;
        public float FindDuration = 30f;
        public float LevitateHeight = 1.4f;
        public float LevitateSpeed = 3f;
        public float LevitateBobAmplitude = 0.06f;
        public float LevitateBobSpeed = 2.5f;

        [Header("Physics")]
        public float ActivationRadius = 3f;
        public float MobileActivationRadius = 1f;
        public float MobileFixedStep = 1f / 30f;
        public float MobileMaxStep = 2f / 30f;
        public int MobileSolverIterations = 4;
        public float DesktopMaxStep = 0.1f;
        public bool NoDistanceSort = true;
        public float FreezeSpeed = 0.35f;
        public bool BuriedCulling = false;
        public bool FrozenBatchMobile = true;
        public Shader ChunkShader;
        public float ChunkDistance = 8f;
        public float BuriedRayLength = 0.35f;
        public bool BuriedSideRays = true;
        public float BuriedNeighborRadius = 0.5f;
        public int BuriedPerFrame = 300;
        public float FreezeDelay = 0.5f;
        public float ActivationUpdateInterval = 0.25f;
        public float LooseScale = 1.5f;
        public float CarMaxDepenetrationVelocity = 1f;
        public float AdCooldown = 180f;
        public float AdInitialDelay = 90f;
        public float RewardedDiscount = 0.25f;
        public float ShelfGiftReward = 15f;
        public float PremiumDiscount = 0.5f;
        [UnityEngine.Serialization.FormerlySerializedAs("LodDistances")] public float[] LodDistancesMobile = { 0f, 4f, 10f };
        public float[] LodDistancesDesktop = { 10f, 20f, 35f };

        [Header("Car look")]
        public Vector3 CarKeyDirection = new Vector3(0.35f, 0.85f, 0.4f);
        public float CarKeyStrength = 0.6f;
        public Color CarUndersideColor = new Color(0.283f, 0.293f, 0.313f, 1f);
        public Color CarWheelColor = new Color(0.106f, 0.106f, 0.118f, 1f);
        public float CarPileShadeFloor = 0.05f;
        public float CarPileShadeHeight = 0.7f;
        public float CarPileShadeStrength = 0.45f;
        public float CarShadowAmbient = 0.55f;

        [Header("Console look")]
        public VolumeProfile ConsoleVolume;
        public float ConsoleSunIntensity = 0.6f;
        public Color ConsoleFogColor = new Color(0.86f, 0.9f, 1f, 1f);
        public float ConsoleFogDensity = 0.012f;
        public ConsoleWoodMap[] ConsoleWood;
        public UnityEngine.Rendering.Universal.ScriptableRendererData ConsoleRendererData;

        [Header("Bomb")]
        public GameObject BombPrefab;
        public float BombChance = 0.35f;
        public int CapsuleBombs = 8;
        public int BombCarReward = 1;
        public float BombRewardMove = 0.15f;
        public float BombRewardWindow = 2.5f;
        public float BombFuseTime = 3f;
        public float BombRadius = 1.2f;
        public float BombForce = 6f;
        public float BombUpwardModifier = 0.5f;
        public float BombHandMultiplier = 0.3f;
        public Vector3 BombHandPosition = new Vector3(-0.3f, -0.22f, 0.55f);
        public Vector3 BombHandPortrait = new Vector3(0f, -0.15f, 0.55f);
        public Vector3 BombHandEuler = new Vector3(0f, 0f, 20f);
        public AudioClip BombFuseClip;
        public AudioClip BombExplodeClip;

        [System.Serializable]
        public struct PileZone
        {
            public Vector3 Center;
            public Vector2 HalfSize;
            public float Share;
        }

        [Header("Piles")]
        public PileZone[] Piles = new PileZone[0];
        public float PileDropHeight = 2.5f;

        [Header("Level")]
        public Vector3 UnstuckCenter = new Vector3(0f, 2.5f, 0f);
        public float FloorY = 0f;
        public Vector3 LevelHalfExtents = new Vector3(20f, 6f, 17f);
        public int CollectiblesTotal = 40;
        public float SpecialHoldTime = 1.2f;
        public float SpecialShake = 0.03f;
        public float SpecialRevealDuration = 0.45f;
        public float SpecialGlowDuration = 1.5f;
        public Sprite UpgradeBackdrop;

        [Header("Save")]
        public float AutosaveInterval = 60f;
        public float SaveMinIntervalSwitch = 60f;
        public float SaveMinIntervalConsole = 30f;
        public float SaveMinIntervalWeb = 5f;

        [Header("Startup")]
        public int SpawnPerFrame = 300;
    }
}
