using UnityEngine;

[CreateAssetMenu(menuName = "DarkOpsMax/Weapon Definition")]
public sealed class WeaponDefinition : ScriptableObject
{
    [SerializeField] private string displayName = "ASSAULT RIFLE";
    [SerializeField] private float damage = 20f;
    [SerializeField] private float range = 120f;
    [SerializeField] private float shotsPerSecond = 8f;
    [SerializeField] private int magazineSize = 30;
    [SerializeField] private int reserveAmmo = 120;
    [SerializeField] private float spreadDegrees = 0.45f;
    [SerializeField] private bool automatic = true;

    public string DisplayName => displayName;
    public float Damage => damage;
    public float Range => range;
    public float ShotsPerSecond => shotsPerSecond;
    public int MagazineSize => magazineSize;
    public int ReserveAmmo => reserveAmmo;
    public float SpreadDegrees => spreadDegrees;
    public bool Automatic => automatic;

    public void ConfigureRuntime(
        string weaponName,
        float weaponDamage,
        float weaponRange,
        float rate,
        int magazine,
        int reserve,
        float spread,
        bool isAutomatic)
    {
        displayName = weaponName;
        damage = weaponDamage;
        range = weaponRange;
        shotsPerSecond = rate;
        magazineSize = magazine;
        reserveAmmo = reserve;
        spreadDegrees = spread;
        automatic = isAutomatic;
    }
}
