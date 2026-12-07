using UnityEngine;

namespace Glassmarsh
{
    public enum MarshWeaponKind { Blade, Bow, Disc, Shield, Lance, Burst, Orbit, Chain, Trap, Wave }

    [CreateAssetMenu(menuName = "Glassmarsh/Weapon", fileName = "Weapon")]
    public sealed class MarshWeapon : ScriptableObject
    {
        public string displayName;
        [TextArea] public string description;
        public MarshWeaponKind kind;
        public Color tint = Color.white;
        [Min(1f)] public float damage = 20f;
        [Min(0.08f)] public float cooldown = 0.45f;
        [Min(0.2f)] public float reach = 3f;
        [Min(0f)] public float projectileSpeed = 12f;
        [Min(0)] public int unlockAfterClears;

        [Tooltip("Selects a distinct attack behavior within this weapon family.")]
        [Range(0, 2)] public int pattern;

        [Tooltip("Number of primary projectiles, shards, or targets for families with multiple payloads.")]
        [Range(1, 8)] public int count = 1;

        [Tooltip("Angle between projectiles, or turn angle for curved waves.")]
        [Range(-90f, 90f)] public float spread = 18f;

        [Tooltip("Distance the keeper moves backwards when firing.")]
        [Min(0f)] public float recoil;
    }
}
