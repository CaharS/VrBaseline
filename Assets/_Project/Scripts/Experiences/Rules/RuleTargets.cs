namespace VrBaseline.Experiences.Rules
{
    // Targets that are only known while playing. Ids of objects never have an @.
    public static class RuleTargets
    {
        public const string Trigger = "@trigger";
        public const string Player = "@player";

        public static bool IsObject(string target) => target.Length > 0 && target[0] != '@';
    }
}
