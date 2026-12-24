using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // The object's own shape is the top of the table. Any of its sides can be sat at.
    [CatalogBehaviour("real-table", typeof(TablePlaceSettings), Description = "Is where your real table is: a seat in front of it moves until both fit.")]
    public class TablePlace : MonoBehaviour, ICatalogBehaviour, IStillBehaviour, ITable
    {
        TablePlaceSettings _settings = new TablePlaceSettings();

        public float UpLimit => _settings.upLimit;
        public float AheadLimit => _settings.aheadLimit;

        public void Configure(object settings) => _settings = (TablePlaceSettings)settings;

        void OnEnable() => PlayerSeating.Register(this);

        void OnDisable() => PlayerSeating.Unregister(this);

        public Pose EdgeFor(Vector3 eyes)
        {
            Transform top = transform;
            Vector3 half = Vector3.zero;
            // Its shape comes before its parts, and those have no mesh of their own.
            if (top.childCount > 0 && top.GetChild(0).TryGetComponent(out MeshFilter shape))
                half = Vector3.Scale(shape.sharedMesh.bounds.extents, shape.transform.localScale);

            Vector3 from = top.InverseTransformPoint(eyes);
            var edge = new Vector3(Mathf.Clamp(from.x, -half.x, half.x), half.y, Mathf.Clamp(from.z, -half.z, half.z));
            bool atItsEnd = Mathf.Abs(from.x) - half.x > Mathf.Abs(from.z) - half.z;
            Vector3 across = atItsEnd ? Vector3.left * Mathf.Sign(from.x) : Vector3.back * Mathf.Sign(from.z);
            if (atItsEnd)
                edge.x = -across.x * half.x;
            else
                edge.z = -across.z * half.z;
            return new Pose(top.TransformPoint(edge), top.rotation * Quaternion.LookRotation(across));
        }
    }
}
