using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    /// <summary>Walks along the sidewalk graph built by PedestrianManager. Very cheap: no physics, no navmesh.</summary>
    public class Pedestrian : MonoBehaviour
    {
        PedestrianManager.Node current, next;
        Vector3 target;
        float speed;
        float waitTimer;
        Animation anim;
        string curAnim = "";
        Transform cam;

        public void Init(PedestrianManager.Node start)
        {
            current = start;
            transform.position = start.position;
            anim = GetComponentInChildren<Animation>(true);
            if (anim != null)
            {
                anim.cullingType = AnimationCullingType.BasedOnRenderers;
                foreach (var n in new[] { "idle", "walk" }) if (anim[n] != null) anim[n].wrapMode = WrapMode.Loop;
            }
            speed = Random.Range(1.3f, 2.1f);
            PickNext();
            waitTimer = Random.Range(0f, 3f);
        }

        void PickNext()
        {
            if (current == null || current.links.Count == 0) { next = null; return; }
            var prev = next;
            var options = new List<PedestrianManager.Node>(current.links);
            if (options.Count > 1 && prev != null) options.Remove(prev);
            var from = current;
            next = options[Random.Range(0, options.Count)];
            Vector3 jitter = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
            target = next.position + jitter;
        }

        void Play(string n)
        {
            if (anim == null || curAnim == n || anim[n] == null) return;
            curAnim = n;
            anim.CrossFade(n, 0.2f);
        }

        void Update()
        {
            if (next == null) { Play("idle"); return; }
            if (waitTimer > 0f) { waitTimer -= Time.deltaTime; Play("idle"); return; }

            Vector3 to = target - transform.position; to.y = 0f;
            float d = to.magnitude;
            if (d < 0.6f)
            {
                current = next;
                if (Random.value < 0.12f) waitTimer = Random.Range(1f, 4f);
                PickNext();
                return;
            }
            Play("walk");
            if (anim != null && anim["walk"] != null) anim["walk"].speed = speed / 1.7f;
            Vector3 dir = to / d;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), 1f - Mathf.Exp(-8f * Time.deltaTime));
            transform.position += dir * speed * Time.deltaTime;
        }
    }
}
