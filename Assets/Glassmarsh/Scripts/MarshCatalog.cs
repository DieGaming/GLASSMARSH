using UnityEngine;

namespace Glassmarsh
{
    [CreateAssetMenu(menuName = "Glassmarsh/Catalog", fileName = "Catalog")]
    public sealed class MarshCatalog : ScriptableObject
    {
        public MarshWeapon[] weapons;
        public MarshUpgrade[] upgrades;
    }
}
