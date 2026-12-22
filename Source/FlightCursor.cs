using UnityEngine;
namespace DriftFlight.CarX {
    // Capture relative motion only while FlightX owns flight input.
    internal sealed class FlightCursor {
        bool savedVisible,owned;
        CursorLockMode savedLock;
        public bool Capture(){
            bool first=!owned;
            if(first){
                savedVisible=Cursor.visible;savedLock=Cursor.lockState;
                owned=true;
            }
            if(Cursor.lockState!=CursorLockMode.Locked)Cursor.lockState=CursorLockMode.Locked;
            if(Cursor.visible)Cursor.visible=false;
            return first;
        }
        public void Release(){
            if(!owned)return;
            owned=false;
            if(Cursor.lockState==CursorLockMode.Locked)Cursor.lockState=savedLock;
            if(!Cursor.visible)Cursor.visible=savedVisible;
        }
    }
}
