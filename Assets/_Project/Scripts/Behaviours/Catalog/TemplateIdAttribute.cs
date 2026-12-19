using System;

namespace VrBaseline.Behaviours.Catalog
{
    // Marks a settings string that names an object template, so saving an experience can bundle it.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TemplateIdAttribute : Attribute
    {
    }
}
