namespace VrBaseline.Behaviours.Catalog
{
    // Port names are written to experience files: never rename one without a migration.
    public interface IPortProvider
    {
        void CollectPorts(PortMap ports);
    }
}
