using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // The right hand's ray for panels. On while at least one panel is in use.
    public class PanelPointer : MonoBehaviour
    {
        [SerializeField] GameObject _ray;

        readonly HashSet<Object> _users = new HashSet<Object>();

        void Awake() => _ray.SetActive(_users.Count > 0);

        public void SetInUse(Object panel, bool inUse)
        {
            if (inUse)
                _users.Add(panel);
            else
                _users.Remove(panel);
            if (_ray != null)
                _ray.SetActive(_users.Count > 0);
        }
    }
}
