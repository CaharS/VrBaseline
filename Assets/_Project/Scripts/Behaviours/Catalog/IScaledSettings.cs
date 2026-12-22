namespace VrBaseline.Behaviours.Catalog
{
    // Settings with lengths that belong to the object and grow with it when it is resized.
    public interface IScaledSettings
    {
        void Scale(float factor);
    }
}
