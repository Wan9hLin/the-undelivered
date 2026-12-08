using UnityEngine;

namespace ImPossible.CompactDistrict
{
    public sealed class DistrictOwnedMaterial : MonoBehaviour
    {
        public Material material;
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
