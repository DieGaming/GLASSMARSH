using System;
using UnityEngine;

namespace Glassmarsh
{
    public enum MarshUpgradeKind
    {
        Edge, Fork, Echo, Power, Tempo, Vitality, Sustain, Slipstream,
        ShieldReturn, LanceReach, BurstFocus, OrbitDuration, ChainLink, TrapRadius, WaveWidth,
        Reach, Stride, Knockback, DodgeWake, Recovery, Precision
    }

    [Flags]
    public enum MarshWeaponFamilies
    {
        Any = 0,
        Blade = 1 << (int)MarshWeaponKind.Blade,
        Bow = 1 << (int)MarshWeaponKind.Bow,
        Disc = 1 << (int)MarshWeaponKind.Disc,
        Shield = 1 << (int)MarshWeaponKind.Shield,
        Lance = 1 << (int)MarshWeaponKind.Lance,
        Burst = 1 << (int)MarshWeaponKind.Burst,
        Orbit = 1 << (int)MarshWeaponKind.Orbit,
        Chain = 1 << (int)MarshWeaponKind.Chain,
        Trap = 1 << (int)MarshWeaponKind.Trap,
        Wave = 1 << (int)MarshWeaponKind.Wave
    }

    [Serializable]
    public struct MarshUpgradeEffect
    {
        public MarshUpgradeKind kind;
        [Min(0f)] public float amount;
    }

    [CreateAssetMenu(menuName = "Glassmarsh/Upgrade", fileName = "Upgrade")]
    public sealed class MarshUpgrade : ScriptableObject
    {
        public string displayName;
        [TextArea] public string description;
        public MarshUpgradeKind kind;
        [Min(0f)] public float amount = 0.25f;
        public MarshWeaponFamilies familyFilter;
        public bool repeatable;
        public MarshUpgradeEffect[] additionalEffects = Array.Empty<MarshUpgradeEffect>();

        public bool CanStack => repeatable;

        public bool IsSignatureFor(MarshWeapon weapon) => weapon != null
            && SignatureFamily(kind) == FamilyOf(weapon.kind)
            && additionalEffects.Length == 0;

        public bool AppliesTo(MarshWeaponKind weapon)
        {
            MarshWeaponFamilies family = FamilyOf(weapon);
            if (familyFilter != MarshWeaponFamilies.Any && (familyFilter & family) == 0)
                return false;
            if (!EffectApplies(kind, family))
                return false;
            foreach (var effect in additionalEffects)
                if (!EffectApplies(effect.kind, family))
                    return false;
            return true;
        }

        private static bool EffectApplies(MarshUpgradeKind effect, MarshWeaponFamilies family)
        {
            MarshWeaponFamilies required = SignatureFamily(effect);
            return required == MarshWeaponFamilies.Any || required == family;
        }

        private static MarshWeaponFamilies FamilyOf(MarshWeaponKind weapon) => (MarshWeaponFamilies)(1 << (int)weapon);

        private static MarshWeaponFamilies SignatureFamily(MarshUpgradeKind effect) => effect switch
        {
            MarshUpgradeKind.Edge => MarshWeaponFamilies.Blade,
            MarshUpgradeKind.Fork => MarshWeaponFamilies.Bow,
            MarshUpgradeKind.Echo => MarshWeaponFamilies.Disc,
            MarshUpgradeKind.ShieldReturn => MarshWeaponFamilies.Shield,
            MarshUpgradeKind.LanceReach => MarshWeaponFamilies.Lance,
            MarshUpgradeKind.BurstFocus => MarshWeaponFamilies.Burst,
            MarshUpgradeKind.OrbitDuration => MarshWeaponFamilies.Orbit,
            MarshUpgradeKind.ChainLink => MarshWeaponFamilies.Chain,
            MarshUpgradeKind.TrapRadius => MarshWeaponFamilies.Trap,
            MarshUpgradeKind.WaveWidth => MarshWeaponFamilies.Wave,
            _ => MarshWeaponFamilies.Any
        };
    }
}
