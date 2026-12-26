using System.Collections.Generic;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // Everything panels have asked about since the document was last changed. Not to be changed itself.
    sealed class ObjectReader
    {
        readonly Dictionary<string, ObjectData> _read = new Dictionary<string, ObjectData>();
        ExperienceDocument _document;
        int _revision;

        // Null when there is no such object.
        public ObjectData Find(ExperienceDocument document, string id)
        {
            if (_document != document || _revision != document.Revision)
            {
                _read.Clear();
                _document = document;
                _revision = document.Revision;
            }
            if (!_read.TryGetValue(id, out ObjectData data))
                _read[id] = data = document.Data.objects.ContainsKey(id) ? document.Read(id) : null;
            return data;
        }
    }
}
