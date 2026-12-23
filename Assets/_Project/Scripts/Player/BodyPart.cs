namespace VrBaseline.Player
{
    // The rigid parts of the body mesh; the number is the place of the part's matrix in the shader.
    public enum BodyPart
    {
        Chest,
        Pelvis,
        LeftUpperArm,
        LeftForearm,
        LeftHand,
        RightUpperArm,
        RightForearm,
        RightHand,
        // Only seen in a mirror.
        Head,
    }
}
