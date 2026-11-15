// Hängt an jedem erzeugten Bauteil. Verknüpft es mit Feature, Attribut und Belegstufe.
using UnityEngine;

namespace Husum
{
    public class BelegTeil : MonoBehaviour
    {
        public string featureId;
        public string featureName;
        public string teil;
        public string attribut;
        public string belegstufe;
        public Material normalMaterial;
        public Material stufenMaterial;
        [TextArea(4, 20)] public string info;

        public void ZeigeBelegstufe(bool an)
        {
            var r = GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = an && stufenMaterial != null ? stufenMaterial : normalMaterial;
        }
    }
}
