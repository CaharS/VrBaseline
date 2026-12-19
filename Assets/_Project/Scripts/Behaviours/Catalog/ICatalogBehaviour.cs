namespace VrBaseline.Behaviours.Catalog
{
    public interface ICatalogBehaviour
    {
        // Receives an instance of the catalog entry's settings type. The loader calls it before Awake
        // (the object is still inactive); calling it again later must apply the change live.
        void Configure(object settings);
    }
}
