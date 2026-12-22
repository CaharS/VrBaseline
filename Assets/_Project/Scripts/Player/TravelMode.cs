namespace VrBaseline.Player
{
    // How the player gets around. All but the first are for editing an experience.
    public enum TravelMode
    {
        Play,
        // As in the experience itself.
        Walk,
        Fly,
        // The player is a giant and the experience a model in front of them.
        Miniature,
    }
}
