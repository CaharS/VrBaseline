namespace VrBaseline.Behaviours.Catalog
{
    public enum WordKind
    {
        // The name of a part of the same object.
        Part,
        // What a resource holds, such as "battery" or "ammo".
        Resource,
        // A material of the palette.
        Material,
        // One of the player's own models.
        Model,
        // One of the experience's own numbers, such as the score.
        Value,
    }
}
