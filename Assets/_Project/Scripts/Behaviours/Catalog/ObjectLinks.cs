using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    // Holds the links defined on one object. First connects in Start, when every linked behaviour is awake.
    public class ObjectLinks : MonoBehaviour
    {
        readonly List<LinkConnection> _connections = new List<LinkConnection>();
        bool _started;

        public int Count => _connections.Count;

        public void Add(LinkConnection connection)
        {
            _connections.Add(connection);
            if (_started && isActiveAndEnabled)
                connection.Connect();
        }

        void Start()
        {
            _started = true;
            ConnectAll();
        }

        void OnEnable()
        {
            if (_started)
                ConnectAll();
        }

        void OnDisable()
        {
            for (int i = 0; i < _connections.Count; i++)
                _connections[i].Disconnect();
        }

        void ConnectAll()
        {
            for (int i = 0; i < _connections.Count; i++)
                _connections[i].Connect();
        }
    }
}
