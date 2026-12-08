using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // A shot playing out, filmed: the world pose of each tracked object (the board's spheres and the shot) sampled every frame
    // (at most SamplesPerSecond) from the moment it is fired until the next shot is ready, so Time Warp can play it backwards. An
    // object destroyed, or not yet tracked, at a sample is recorded as gone.
    public sealed class ShotRecording
    {
        public struct Pose
        {
            public bool present;
            public Vector3 position, scale;
            public Quaternion rotation;
        }

        readonly List<GameObject> tracked = new List<GameObject>();
        readonly List<Pose[]> frames = new List<Pose[]>();
        readonly List<float> times = new List<float>();
        public int Tracked => tracked.Count;
        public int Frames => frames.Count;
        public float Duration { get; private set; }
        public bool Finished { get; private set; }
        public const float SamplesPerSecond = 60;
        float sinceSample;

        // Starts following an object; returns its index.
        public int Track(GameObject target)
        {
            int index = tracked.IndexOf(target);
            if (index >= 0) return index;
            tracked.Add(target);
            return tracked.Count - 1;
        }

        public void Sample(float elapsed)
        {
            if (Finished) return;
            Duration += Mathf.Max(0, elapsed); sinceSample += Mathf.Max(0, elapsed);
            if (frames.Count > 0 && sinceSample < 1 / SamplesPerSecond) return;
            sinceSample = 0;
            var poses = new Pose[tracked.Count];
            for (int i = 0; i < tracked.Count; i++)
            {
                var target = tracked[i];
                if (!target || !target.activeInHierarchy) continue;
                var t = target.transform;
                poses[i] = new Pose { present = true, position = t.position, rotation = t.rotation, scale = t.lossyScale };
            }
            frames.Add(poses); times.Add(Duration);
        }

        // The last moment is always kept.
        public void Finish() { if (Finished) return; sinceSample = float.MaxValue; Sample(0); Finished = true; }

        // The object's pose at a time into the recording, eased between samples; gone if it was gone at either.
        public Pose PoseAt(int index, float time)
        {
            if (frames.Count == 0) return default;
            int after = times.BinarySearch(time);
            if (after < 0) after = ~after;
            if (after <= 0) return At(0, index);
            if (after >= frames.Count) return At(frames.Count - 1, index);
            Pose a = At(after - 1, index), b = At(after, index);
            if (!a.present || !b.present) return time - times[after - 1] < times[after] - time ? a : b;
            float p = Mathf.InverseLerp(times[after - 1], times[after], time);
            return new Pose { present = true, position = Vector3.Lerp(a.position, b.position, p), rotation = Quaternion.Slerp(a.rotation, b.rotation, p), scale = Vector3.Lerp(a.scale, b.scale, p) };
        }

        Pose At(int frame, int index) => index < frames[frame].Length ? frames[frame][index] : default;
    }
}
