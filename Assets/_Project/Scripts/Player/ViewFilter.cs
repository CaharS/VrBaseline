namespace VrBaseline.Player
{
    // Changes all that is seen, one at a time. Names are part of the format.
    public enum ViewFilter
    {
        None,
        NightVision,
        Pixels,
        BlackAndWhite,
        HueShift,
        HueCycle,
        Fisheye,

        // Objects behind walls; the rest of the view stays as it is.
        XRay,
    }
}
