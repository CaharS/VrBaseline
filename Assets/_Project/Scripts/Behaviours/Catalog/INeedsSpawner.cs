namespace VrBaseline.Behaviours.Catalog
{
    // Behaviours that create objects from templates; the loader hands them the spawner before Awake.
    public interface INeedsSpawner
    {
        void SetSpawner(IObjectSpawner spawner);
    }
}
