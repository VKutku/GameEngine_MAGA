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

    [Header("Melee Settings (Close Range)")]
    [SerializeField, Min(0.05f)] private float hitRadius = 0.35f;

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

    public float HitRadius => hitRadius;
}