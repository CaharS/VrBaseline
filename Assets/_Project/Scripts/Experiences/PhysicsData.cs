namespace VrBaseline.Experiences
{
    // mass matters only for objects with a body (grabbable, physical).
    public class PhysicsData
    {
        public float mass = 1f;
        public float bounciness;
        public float friction = 0.6f;
        // Nets and sand: whatever hits it bounces only as little as this surface does.
        public bool absorbs;
        // Rolling and spinning slow down gently until the object rests, instead of going on forever.
        public bool eco = true;
    }
}
