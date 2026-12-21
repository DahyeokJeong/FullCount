using UnityEngine;

namespace FullCount
{
    // Keep separate guards for independent actions. Held controls use pointer ownership.
    internal struct TapGuard
    {
        double nextTime;

        public bool Accept()
        {
            double now = Time.unscaledTimeAsDouble;
            if (now < nextTime) return false;
            nextTime = now + .18;
            return true;
        }
    }
}
