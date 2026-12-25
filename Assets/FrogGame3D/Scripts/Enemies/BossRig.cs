using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Moves the limbs of a boss: a swing while walking, a slow sway, and a raised pose before attacks.</summary>
    public class BossRig : MonoBehaviour
    {
        /// <summary>All angles are in degrees and are added to the pose of the prefab.</summary>
        [Serializable]
        public class Part
        {
            public Transform joint;
            public Vector3 walkSwing;
            public Vector3 sway;
            [Tooltip("Reached while the boss announces an attack.")]
            public Vector3 raised;
            [Tooltip("Shifts the swing, so limbs do not move together. 0.5 = opposite.")]
            [Range(0, 1)] public float phase;
            [NonSerialized] public Quaternion rest;
        }

        [SerializeField] private List<Part> parts = new List<Part>();
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Material calm;
        [SerializeField] private Material enraged;
        [Tooltip("Steps per second.")]
        [SerializeField, Min(0)] private float walkRate = 1.6f;
        [SerializeField, Min(0)] private float swayRate = 0.5f;

        private float walkTime, swayTime, walking, raising;

        private void Awake()
        {
            foreach (Part part in parts) part.rest = part.joint.localRotation;
        }

        public void SetEnraged(bool value)
        {
            foreach (Renderer item in renderers) item.sharedMaterial = value ? enraged : calm;
        }

        public void Tick(bool isWalking, bool isRaised, float deltaTime)
        {
            walkTime += deltaTime * walkRate;
            swayTime += deltaTime * swayRate;
            walking = Mathf.MoveTowards(walking, isWalking ? 1 : 0, deltaTime * 5);
            raising = Mathf.MoveTowards(raising, isRaised ? 1 : 0, deltaTime * 5);
            float raise = Mathf.SmoothStep(0, 1, raising);
            foreach (Part part in parts)
            {
                float swing = Mathf.Sin((walkTime + part.phase) * Mathf.PI * 2) * walking, sway = Mathf.Sin((swayTime + part.phase) * Mathf.PI * 2);
                part.joint.localRotation = part.rest * Quaternion.Euler(part.walkSwing * swing + part.sway * sway + part.raised * raise);
            }
        }
    }
}
