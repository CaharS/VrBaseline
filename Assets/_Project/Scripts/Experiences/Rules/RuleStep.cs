namespace VrBaseline.Experiences.Rules
{
    // One line of a rule: what it is about. Files leave out whatever is as it is here.
    public abstract class RuleStep
    {
        // Path of an object or a part; one of the names in RuleTargets for what is only known while playing.
        public string target = "";

        // "behaviour.port" of the target, or a state every object has (see ObjectState). Empty for a number of the game.
        public string port = "";

        // Name of a number of the game.
        public string value = "";
    }
}
