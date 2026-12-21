using System;
namespace DriftFlight { public static class SupportLoad {
 public static float Fraction(float cg,float nose,float main,int unit) {
  float d=nose-main;
  float n=Math.Abs(d)<.01f?.24f:Math.Max(.10f,Math.Min(.40f,(cg-main)/d));
  return unit==0?n:(1-n)*.5f;
 }
}}
