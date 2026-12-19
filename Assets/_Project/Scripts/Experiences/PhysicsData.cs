namespace VrBaseline.Experiences
{
    // mass matters only for objects with a body (grabbable, physical).
    public class PhysicsData
    {
        public float mass = 1f;
        public float bounciness;
        public float friction = 0.6f;
    }
}
