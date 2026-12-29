using UnityEngine;
namespace DriftFlight.CarX {
    // Capture relative motion only while FlightX owns flight input.
    internal sealed class FlightCursor {
        bool savedVisible,owned,menu;
        CursorLockMode savedLock;
        public void ShowMenu(){
            if(!owned){savedVisible=Cursor.visible;savedLock=Cursor.lockState;owned=true;}
            menu=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        public bool Capture(){
            bool first=!owned;menu=false;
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
            if(Cursor.lockState==(menu?CursorLockMode.None:CursorLockMode.Locked))Cursor.lockState=savedLock;
            if(Cursor.visible==menu)Cursor.visible=savedVisible;
            menu=false;
        }
    }
}
