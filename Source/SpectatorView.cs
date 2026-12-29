using System;
using UnityEngine;

namespace DriftFlight.CarX {
    // Read the native spectator UI without changing the player or vehicle binding.
    internal sealed class SpectatorView {
        sealed class Panel {
            readonly Type type;
            Component panel;
            float nextScan;

            public Panel(string name) { type = RoomScope.GameType(name); }

            public bool Active() {
                if (type == null) return false;
                try {
                    if (!panel && Time.unscaledTime >= nextScan) {
                        nextScan = Time.unscaledTime + .5f;
                        foreach (var item in UnityEngine.Object.FindObjectsByType(type,
                            FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                            if (item is Component c) {
                                panel = c;
                                if (c.gameObject.activeInHierarchy) break;
                            }
                        }
                    }
                    return panel && panel.gameObject.activeInHierarchy && RoomScope.Flag(panel, "isActive");
                } catch { return false; }
            }
        }

        readonly Panel stats = new Panel("HUD.UIRaceStatsContext");
        readonly Panel watch = new Panel("HUD.UIWatchPlayerContext");
        public bool Watching { get; private set; }
        public bool PlayerList { get; private set; }

        public static Component Target() {
            try {
                return RoomScope.Get(RoomScope.StaticGet("CameraSwitch", "instance"), "targetRaceCar") as Component;
            } catch { return null; } // Car changes can destroy the previous target.
        }

        public void Refresh(bool online, Component local, Component target) {
            PlayerList = online && (Input.GetKey(KeyCode.Tab) || stats.Active());
            bool remote = false;
            if (online && target && target != local) {
                try { remote = RoomScope.Get(target, "isLocalPlayer") is bool mine && !mine; }
                catch { /* During a target switch use the native watch panel. */ }
            }
            Watching = SyncRules.Spectating(online, online && watch.Active(), remote);
        }
    }
}
