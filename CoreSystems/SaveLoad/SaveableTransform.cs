using System;
using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>
    /// Sample <see cref="ISaveable"/>: saves this object's position and rotation. Copy its shape for your own systems:
    /// a stable serialized key, a small serializable state struct, and a version you increase when the struct changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SaveableTransform : MonoBehaviour, ISaveable
    {
        private const int k_version = 1;

        [Tooltip("Stable unique key. Generated once; keep it when renaming or moving the object.")]
        [SerializeField] private string m_saveKey;

        /// <inheritdoc/>
        public string SaveKey => m_saveKey;

        /// <inheritdoc/>
        public int SaveVersion => k_version;

        private void Reset()
        {
            m_saveKey = Guid.NewGuid().ToString("N");
        }

        /// <summary>Assigns the key in code, for objects created at runtime. Call before registering.</summary>
        public void SetSaveKey(string saveKey)
        {
            m_saveKey = saveKey;
        }

        /// <inheritdoc/>
        public string CaptureState()
        {
            var state = new State { Position = transform.position, Rotation = transform.rotation };
            return JsonUtility.ToJson(state);
        }

        /// <inheritdoc/>
        public void RestoreState(string state, int version)
        {
            if (version != k_version || string.IsNullOrEmpty(state))
            {
                Debug.LogWarning($"[SaveableTransform] '{name}' skipped state version {version}.", this);
                return;
            }

            State restored = JsonUtility.FromJson<State>(state);
            transform.SetPositionAndRotation(restored.Position, restored.Rotation);
        }

        [Serializable]
        private struct State
        {
            public Vector3 Position;
            public Quaternion Rotation;
        }
    }
}
