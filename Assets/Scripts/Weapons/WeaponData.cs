using UnityEngine;

public enum WeaponCategory
{
    Rifle,
    Pistol,
    Melee
}

public enum FireMode
{
    SemiAuto,
    FullAuto
}

[CreateAssetMenu(menuName = "Weapons/Weapon Data", fileName = "NewWeaponData")]
public class WeaponData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string weaponName = "New Weapon";
    [SerializeField] private WeaponCategory category = WeaponCategory.Rifle;
    [SerializeField] private GameObject weaponPrefab;

    [Header("Combat Stats")]
    [SerializeField] private float damage = 24f;
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private float range = 100f;

    [Header("Firearm Settings (Rifle / Pistol)")]
    [SerializeField] private FireMode fireMode = FireMode.SemiAuto;
    [SerializeField, Min(1)] private int pelletsPerShot = 1;
    [SerializeField, Min(0f)] private float spreadAngle = 0f;
    [SerializeField, Min(1)] private int magazineSize = 6;
    [SerializeField, Min(0.1f)] private float reloadTime = 1.5f;
    [SerializeField] private ItemDefinition ammoItem;

    [Header("Visual Recoil Settings")]
    [SerializeField, Min(0f)] private float recoilKickBack = 0.06f;
    [SerializeField, Min(0f)] private float recoilKickUp = 5f;
    [SerializeField, Min(1f)] private float recoilReturnSpeed = 12f;

    [Header("Melee Settings (Close Range)")]
    [SerializeField, Min(0.05f)] private float hitRadius = 0.35f;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip attackClip;
    [SerializeField] private AudioClip reloadClip;
    [SerializeField] private AudioClip emptyClip;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip equipClip;
    [SerializeField, Range(0f, 1f)] private float attackVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float secondaryVolume = 0.7f;

    public string WeaponName => weaponName;
    public WeaponCategory Category => category;
    public GameObject WeaponPrefab => weaponPrefab;

    public float Damage => damage;
    public float FireRate => fireRate;
    public float Range => range;

    public FireMode FireMode => fireMode;
    public int PelletsPerShot => pelletsPerShot;
    public float SpreadAngle => spreadAngle;
    public int MagazineSize => magazineSize;
    public float ReloadTime => reloadTime;
    public ItemDefinition AmmoItem => ammoItem;

    public float RecoilKickBack => recoilKickBack;
    public float RecoilKickUp => recoilKickUp;
    public float RecoilReturnSpeed => recoilReturnSpeed;

    public float HitRadius => hitRadius;

    public AudioClip AttackClip => attackClip;
    public AudioClip ReloadClip => reloadClip;
    public AudioClip EmptyClip => emptyClip;
    public AudioClip HitClip => hitClip;
    public AudioClip EquipClip => equipClip;
    public float AttackVolume => attackVolume;
    public float SecondaryVolume => secondaryVolume;
}