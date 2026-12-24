using UnityEngine;

namespace FrogGame
{
    /// <summary>A frog that bugs can land on and bite.</summary>
    public interface IPrey
    {
        /// <summary>False once the frog is dead, flung or covered by another frog, so the bugs look for a new one.</summary>
        bool CanBeBitten { get; }
        /// <summary>Top of the head, where bugs land.</summary>
        Vector3 HeadPosition { get; }
        void TakeBite(float damage, BugData bug);
    }
}
