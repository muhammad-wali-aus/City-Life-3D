using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    /// <summary>A named place a delivery can be dropped off at. Placed in the scene by the CityBuilder.</summary>
    public class MissionLocation : MonoBehaviour
    {
        public string displayName = "Location";
        public Vector3 Position { get { return transform.position; } }
    }

    /// <summary>A job board / pick-up point. Press F nearby to accept a delivery.</summary>
    public class MissionDepot : MonoBehaviour
    {
        public string displayName = "Depot";
    }

    public class MissionObjective
    {
        public string description;
        public Vector3 position;
        public float radius = 7f;
        public string locationName;
    }

    /// <summary>
    /// Base class for every mission type. To add a new type (taxi, race, courier chain...) derive from this,
    /// fill <see cref="objectives"/> and implement <see cref="OnObjectiveReached"/>; MissionManager, HUD markers,
    /// notifications and rewards are shared.
    /// </summary>
    public abstract class Mission
    {
        public string title;
        public string description;
        public int reward;
        public float parTime;
        public float elapsed;
        public List<MissionObjective> objectives = new List<MissionObjective>();
        public int index;

        public MissionObjective Current { get { return index < objectives.Count ? objectives[index] : null; } }
        public bool IsComplete { get { return index >= objectives.Count; } }

        /// <summary>Called when the player reaches the current objective. Return a short toast text (or null).</summary>
        public abstract string OnObjectiveReached(MissionObjective o);

        public virtual int TimeBonus()
        {
            if (parTime <= 0f || elapsed >= parTime) return 0;
            return Mathf.RoundToInt(reward * 0.5f * (1f - elapsed / parTime));
        }
    }

    public class DeliveryMission : Mission
    {
        public DeliveryMission(MissionDepot from, MissionLocation to, int rewardAmount, float par)
        {
            title = "Delivery: " + to.displayName;
            description = "Take the order from " + from.displayName + " to " + to.displayName + ".";
            reward = rewardAmount;
            parTime = par;
            objectives.Add(new MissionObjective
            {
                description = "Deliver the order to " + to.displayName,
                position = to.Position,
                radius = 7f,
                locationName = to.displayName
            });
        }

        public override string OnObjectiveReached(MissionObjective o)
        {
            index++;
            return "Order delivered!";
        }
    }
}
