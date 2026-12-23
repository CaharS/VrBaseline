namespace VrBaseline.Player
{
    // Names are part of the experience data format and of the player's profile.
    public enum BodyKind
    {
        // In an experience: whatever the player has chosen in the hub.
        PlayersChoice,
        FullBody,
        Legless,
        Armless,
        HeadAndArms,
        HandsOnly,
        // Not a look but a vehicle: only for an experience.
        Drone,
    }
}
