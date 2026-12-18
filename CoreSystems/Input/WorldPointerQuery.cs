using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// The collider under the mouse, shared by world hover and selection. Caches one raycast per frame, camera and
    /// mouse position, with Unity's defaults: every layer except Ignore Raycast, unlimited range.
    /// </summary>
    public sealed class WorldPointerQuery
    {
        private readonly InputGate m_gate;
        private int m_frame = -1;
        private Camera m_camera;
        private Vector2 m_position;
        private Collider m_hit;

        /// <summary>Creates a query that returns nothing while <paramref name="gate"/> blocks world input.</summary>
        public WorldPointerQuery(InputGate gate)
        {
            m_gate = gate ?? throw new ArgumentNullException(nameof(gate));
        }

        /// <summary>World position of the cached hit; read after <see cref="Hit"/> returned a collider.</summary>
        public Vector3 HitPosition { get; private set; }

        /// <summary>The nearest collider under the mouse, or null without a camera, mouse or hit, or while the gate
        /// blocks world input. The gate is checked on every call, including cached ones.</summary>
        public Collider Hit(Camera camera)
        {
            Mouse mouse = Mouse.current;
            if (camera == null || mouse == null || m_gate.BlocksWorldInput)
            {
                return null;
            }

            Vector2 position = mouse.position.ReadValue();
            if (m_frame != Time.frameCount || m_camera != camera || m_position != position)
            {
                m_frame = Time.frameCount;
                m_camera = camera;
                m_position = position;
                bool isHit = Physics.Raycast(camera.ScreenPointToRay(position), out RaycastHit hit);
                m_hit = isHit ? hit.collider : null;
                HitPosition = hit.point;
            }

            return m_hit;
        }
    }
}
