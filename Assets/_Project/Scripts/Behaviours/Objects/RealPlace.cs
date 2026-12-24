using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // The object's own shape is what the real thing looks like here. A pole stands upright in it, anything else has its back
    // where the object looks.
    [CatalogBehaviour("real-place", typeof(RealPlaceSettings), Description = "Is where a real thing of yours is: hold on to the real one and this one comes to your hand.")]
    public class RealPlace : MonoBehaviour, ICatalogBehaviour, IStillBehaviour, IRealPlace
    {
        RealPlaceSettings _settings = new RealPlaceSettings();

        public RealThingKind Kind => _settings.what;
        public float Reach => _settings.reach;
        public Transform Frame => transform;

        public Vector3 Size
        {
            get
            {
                Transform whole = transform;
                // Its shape comes before its parts, and those have no mesh of their own.
                return whole.childCount > 0 && whole.GetChild(0).TryGetComponent(out MeshFilter shape)
                    ? Vector3.Scale(shape.sharedMesh.bounds.size, shape.transform.localScale)
                    : Vector3.zero;
            }
        }

        public void Configure(object settings) => _settings = (RealPlaceSettings)settings;

        void OnEnable() => RealMatching.Register(this);

        void OnDisable() => RealMatching.Unregister(this);

        public void SetMatched(bool matched)
        {
            int player = 1 << PlayerRig.Layer;
            foreach (Collider collider in GetComponentsInChildren<Collider>(true))
            {
                if (matched)
                    collider.excludeLayers |= player;
                else
                    collider.excludeLayers &= ~player;
            }
        }
    }
}
