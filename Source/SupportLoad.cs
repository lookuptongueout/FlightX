using System;
namespace DriftFlight { public static class SupportLoad {
 public static float Force(float mass,float sprung,float gravity,float travel,float extension,float verticalSpeed) {
  float spring=sprung*gravity/Math.Max(.05f,travel*.5f);
  float damping=1.65f*(float)Math.Sqrt(spring*sprung);
  return Math.Min(mass*gravity*1.6f,Math.Max(0f,spring*(travel-extension)-damping*verticalSpeed));
 }
 public static float Fraction(float cg,float nose,float main,int unit) {
  float d=nose-main;
  float n=Math.Abs(d)<.01f?.24f:Math.Max(.10f,Math.Min(.40f,(cg-main)/d));
  return unit==0?n:(1-n)*.5f;
 }
}}
