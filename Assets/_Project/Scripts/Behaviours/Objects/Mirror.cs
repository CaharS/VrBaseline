using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    [CatalogBehaviour("mirror", typeof(MirrorSettings), Description = "Shows the player, and what they hold and wear.")]
    public class Mirror : MonoBehaviour, ICatalogBehaviour, IStillBehaviour, IMirror
    {
        [SerializeField] MirrorSettings _settings = new MirrorSettings();

        public Pose Surface => new Pose(transform.position + transform.forward * _settings.front, transform.rotation);
        public Vector2 Size => new Vector2(_settings.width, _settings.height);

        public void Configure(object settings) => _settings = (MirrorSettings)settings;

        void OnEnable() => PlayerReflection.Register(this);

        void OnDisable() => PlayerReflection.Unregister(this);
    }
}
