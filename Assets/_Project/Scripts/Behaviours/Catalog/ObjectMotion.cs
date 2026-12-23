namespace VrBaseline.Behaviours.Catalog
{
    // How a behaviour lets its object move. An object has at most one that decides this.
    public enum ObjectMotion
    {
        // Leaves it to the others.
        Any,
        // Moves about with a body of its own, which only whole objects have.
        Free,
        // Keeps the object or part where it is, or on its own track.
        Anchored,
    }
}
