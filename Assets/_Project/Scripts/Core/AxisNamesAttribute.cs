using System;

namespace VrBaseline.Core
{
    // What the numbers of a vector are called where X, Y and Z would say nothing. Those without a name are not offered.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class AxisNamesAttribute : Attribute
    {
        readonly string[] _names;

        public AxisNamesAttribute(params string[] names) => _names = names;

        // Null for none.
        public string this[int axis] => axis < _names.Length ? _names[axis] : null;
    }
}
