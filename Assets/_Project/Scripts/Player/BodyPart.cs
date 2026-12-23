namespace VrBaseline.Player
{
    // The rigid parts of the body mesh; the number is the place of the part's matrix in the shader.
    public enum BodyPart
    {
        Chest,
        Pelvis,
        Belt,
        LeftUpperArm,
        LeftForearm,
        LeftHand,
        RightUpperArm,
        RightForearm,
        RightHand,
        LeftThigh,
        LeftShin,
        LeftFoot,
        RightThigh,
        RightShin,
        RightFoot,
        // Only seen in a mirror.
        Head,
    }
}
