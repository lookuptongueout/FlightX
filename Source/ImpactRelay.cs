using System;
using UnityEngine;
namespace DriftFlight.CarX
{
    public sealed class ImpactRelay : MonoBehaviour
    {
        internal Action<Collision> Impact;
        void OnCollisionEnter(Collision hit){Impact?.Invoke(hit);}
    }
}
