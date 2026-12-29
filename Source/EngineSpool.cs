using System;

namespace DriftFlight
{
    // Fictional game engine settings, deliberately not actual aircraft specifications.
    public sealed class EngineSpool
    {
        public const float StartSeconds = 5f;
        float stopStart, stopTime;
        public const float StopSeconds=4f;
        public const float IdleRpm = 0.28f;
        public enum State { Off, Starting, Ready, Stopping }
        public State Mode { get; private set; }
        public float Rpm { get; private set; }
        public float Throttle { get; private set; }
        public float StartupProgress { get; private set; }
        public bool Ready => Mode == State.Ready;
        public float Power => Ready ? Clamp01((Rpm - IdleRpm) / (1f - IdleRpm)) : 0f;

        internal void CopyFrom(EngineSpool other){
            Mode=other.Mode;Rpm=other.Rpm;Throttle=other.Throttle;StartupProgress=other.StartupProgress;
            stopStart=other.stopStart;stopTime=other.stopTime;
        }
        public void Toggle()
        {
            if (Mode == State.Off || Mode == State.Stopping)
            {
                Mode = State.Starting;
                Rpm = 0f;
                StartupProgress = 0f;
            }
            else {Mode = State.Stopping; stopStart=Rpm;stopTime=0;}
            Throttle = 0f;
        }

        public void CutThrottle() { Throttle=0f; }
        public void Fail() { Mode=State.Off; Rpm=0; Throttle=0; StartupProgress=0; }

        public void AdjustThrottle(float change)
        {
            if (Ready) Throttle = Clamp01(Throttle + change);
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            switch (Mode)
            {
                case State.Starting:
                    StartupProgress = Clamp01(StartupProgress + dt / StartSeconds);
                    Rpm = IdleRpm * StartupProgress * StartupProgress * (3f - 2f * StartupProgress);
                    if (StartupProgress >= 0.99999f)
                    {
                        StartupProgress = 1f;
                        Mode = State.Ready;
                        Rpm = IdleRpm;
                    }
                    break;
                case State.Ready:
                    float target = IdleRpm + (1f - IdleRpm) * Throttle;
                    float tau = target > Rpm ? 1.05f : .85f;
                    Rpm += (target - Rpm) * (1f - (float)Math.Exp(-dt / tau));
                    break;
                case State.Stopping:
                    stopTime=Clamp01(stopTime+dt/StopSeconds);
                    Rpm=stopStart*(1f-stopTime*stopTime*(3f-2f*stopTime));
                    if (stopTime>=1f) { Rpm = 0f; StartupProgress = 0f; Mode = State.Off; }
                    break;
            }
        }
        static float Clamp01(float x) => Math.Max(0f, Math.Min(1f, x));
    }
}
