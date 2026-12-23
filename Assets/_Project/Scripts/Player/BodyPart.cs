namespace VrBaseline.Player
{
    // The rigid parts of the body mesh; the number is the place of the part's matrix in the shader.
    // Both arms have the same parts in the same order.
    public enum BodyPart
    {
        Chest,
        Pelvis,
        LeftUpperArm,
        LeftForearm,
        LeftHand,
        LeftIndex,
        LeftFingers,
        RightUpperArm,
        RightForearm,
        RightHand,
        RightIndex,
        RightFingers,
        // Only seen in a mirror.
        Head,
    }
}
