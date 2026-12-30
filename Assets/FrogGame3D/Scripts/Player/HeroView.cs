using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Animates the placeholder hero in code. A final model with an Animator only has to replace this component
    /// and its children.
    /// </summary>
    public class HeroView : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private Transform cape;
        [SerializeField] private Transform leftArm, rightArm, leftLeg, rightLeg;

        [Header("Running")]
        [Tooltip("Steps per second at full speed.")]
        [SerializeField, Min(0)] private float stepRate = 3.2f;
        [SerializeField, Min(0)] private float hopHeight = 0.16f;
        [SerializeField] private float legSwing = 45f;
        [SerializeField] private float lean = 10f;
        [Tooltip("How far the cape lifts at full speed.")]
        [SerializeField] private float capeLift = 38f;

        [Header("Combat")]
        [SerializeField] private RendererFlash flash;
        [SerializeField, Min(0.05f)] private float swingSeconds = 0.2f;
        [Tooltip("Seconds the sword takes to return to rest.")]
        [SerializeField, Min(0.05f)] private float returnSeconds = 0.18f;
        [Tooltip("How far the sword turns to each side of the target, in degrees.")]
        [SerializeField, Range(0, 180)] private float swingAngle = 105f;
        [Tooltip("Direction of the blade in the arm's model.")]
        [SerializeField] private Vector3 bladeDirection = new Vector3(0.7f, 0.6f, 0.55f);

        private float phase, age, run, swingAge = 10, swingSide, deathAge;
        private bool dead;
        private float spinLeft, spinAngle, leapSeconds, leapAge = 10, shieldLeft;

        /// <summary>Whirls around with the sword held out.</summary>
        public void Spin(float seconds) => spinLeft = seconds;

        /// <summary>Jumps high and comes down after exactly this time.</summary>
        public void Leap(float seconds)
        {
            leapSeconds = seconds;
            leapAge = 0;
        }

        /// <param name="side">1 swings from right to left, -1 the other way.</param>
        public void Swing(float side)
        {
            swingAge = 0;
            swingSide = side;
        }

        public void ShowHurt() => flash.Play();
        public void ShowDeath() => dead = true;

        /// <summary>Stands up again and glows while nothing can hurt it.</summary>
        public void ShowRevival(float shieldSeconds)
        {
            dead = false;
            deathAge = 0;
            shieldLeft = shieldSeconds;
        }

        /// <summary>Falls over backwards. Replaces Tick once the frog is dead.</summary>
        public void TickDeath(float deltaTime)
        {
            flash.Tick(deltaTime);
            if (!dead) return;
            deathAge += deltaTime;
            float t = Mathf.Clamp01(deathAge / 0.45f);
            model.localRotation = Quaternion.Euler(-88 * t * t, 0, 0);
            model.localPosition = Vector3.up * (0.3f * t + Mathf.Sin(t * Mathf.PI) * 0.7f);
            model.localScale = Vector3.one;
            cape.localRotation = Quaternion.identity;
            leftArm.localRotation = Quaternion.Euler(0, 0, -70 * t);
            rightArm.localRotation = Quaternion.Euler(0, 0, 30 * t);
        }

        /// <param name="speed">0 = standing, 1 = running at full speed.</param>
        public void Tick(float speed, float deltaTime)
        {
            age += deltaTime;
            flash.Tick(deltaTime);
            if (shieldLeft > 0)
            {
                shieldLeft -= deltaTime;
                flash.SetState(shieldLeft > 0 ? new Color(1.4f, 1.2f, 0.5f, 0.35f + 0.3f * Mathf.Sin(age * 16)) : Color.clear, false);
            }
            run = Mathf.MoveTowards(run, speed, deltaTime * 8);
            // One full swing of the legs is two steps.
            phase = Mathf.Repeat(phase + deltaTime * stepRate * Mathf.PI * run, Mathf.PI * 2);
            float swing = Mathf.Sin(phase);
            float hop = Mathf.Abs(Mathf.Cos(phase)) * run;
            float breath = Mathf.Sin(age * 2.6f) * 0.025f * (1 - run);
            float squash = breath + (hop - 0.5f * run) * 0.1f;

            model.localPosition = Vector3.up * (hop * hopHeight);
            model.localRotation = Quaternion.Euler(lean * run, 0, swing * 4 * run);
            model.localScale = new Vector3(1 - squash * 0.5f, 1 + squash, 1 - squash * 0.5f);
            leftLeg.localRotation = Quaternion.Euler(swing * legSwing * run, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-swing * legSwing * run, 0, 0);
            leftArm.localRotation = Quaternion.Euler(-swing * 35 * run, 0, 0);
            AnimateSword(Quaternion.Euler(swing * 12 * run + breath * 120, 0, 0), deltaTime);
            float flutter = Mathf.Sin(age * 14) * 5 * run + Mathf.Sin(age * 2) * 2;
            cape.localRotation = Quaternion.Euler(capeLift * run + flutter, 0, 0);
            AnimateSpecials(deltaTime);
        }

        private void AnimateSpecials(float deltaTime)
        {
            if (spinLeft > 0)
            {
                spinLeft -= deltaTime;
                spinAngle += 1500 * deltaTime;
                model.localRotation = Quaternion.Euler(0, spinAngle, 0);
                rightArm.localRotation = Quaternion.FromToRotation(bladeDirection, new Vector3(1, 0.1f, 0.2f));
                cape.localRotation = Quaternion.Euler(55, 0, 0);
            }
            if (leapAge >= leapSeconds) return;
            leapAge += deltaTime;
            float t = Mathf.Clamp01(leapAge / leapSeconds);
            // Rises slowly and comes down hard.
            model.localPosition = Vector3.up * (Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI) * 3.2f);
            model.localRotation = Quaternion.Euler(t < 0.7f ? -20 : 30, t * 360, 0);
            rightArm.localRotation = Quaternion.FromToRotation(bladeDirection, t < 0.8f ? new Vector3(0, 1, -0.3f) : new Vector3(0, 0, 1));
        }

        /// <summary>Sweeps the blade flat across the front, then back to rest.</summary>
        private void AnimateSword(Quaternion rest, float deltaTime)
        {
            swingAge += deltaTime;
            float back = Mathf.Clamp01((swingAge - swingSeconds) / returnSeconds);
            if (back >= 1)
            {
                rightArm.localRotation = rest;
                return;
            }
            float t = FrogGame.Easing.OutCubic(Mathf.Clamp01(swingAge / swingSeconds));
            float angle = Mathf.Lerp(swingAngle, -swingAngle, t) * swingSide;
            Quaternion flat = Quaternion.FromToRotation(bladeDirection, Quaternion.Euler(0, angle, 0) * Vector3.forward);
            rightArm.localRotation = Quaternion.Slerp(flat, rest, back);
            model.localRotation *= Quaternion.Euler(0, angle * 0.3f * (1 - back), 0);
        }
    }
}
