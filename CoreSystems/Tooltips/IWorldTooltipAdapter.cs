using UnityEngine;

namespace UnityStarter.CoreSystems
{
    /// <summary>Turns the collider under the mouse into world help. Read-only: it never selects or commands.</summary>
    public interface IWorldTooltipAdapter
    {
        /// <summary>A stable identity for the object behind <paramref name="hit"/>, or null when it has no help.</summary>
        object Resolve(Collider hit);

        /// <summary>The target's current help, or null when it is gone or has none.</summary>
        TooltipContent Read(object target);

        /// <summary>Where the tooltip points to, in world space.</summary>
        Vector3 Anchor(object target);
    }
}
