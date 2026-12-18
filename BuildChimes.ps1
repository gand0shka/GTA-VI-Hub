# GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
# GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
Add-Type @"
using System;
using System.IO;
using static System.Math;
public static class HubSound {
 const int rate=44100;
 static double Sinus(double cycles)=>Sin(2*PI*cycles);
 static double Note(double x,double f,double decay){
   if(x<0)return 0;
   return (1-Exp(-60*x))*Exp(-decay*x)*(Sinus(f*x)+.22*Sinus(f*2.002*x)+.08*Sinus(f*3.003*x));
 }
 public static void Render(string path,int theme,int length){
  int n=rate*length;
  var samples=new double[n];
  var random=new Random(31);
  double lo=0,mid=0,phase=0,peak=.01;
  for(int i=0;i<n;i++){
   double t=i/(double)rate,u=t/length,x=t-length*.52;
   double noise=random.NextDouble()*2-1;
   lo+=.016*(noise-lo);mid+=.19*(noise-mid);
   double y;
   if(theme==0){
    y=.38*Note(t,110,.48)+.22*Note(t-.14*length,164.81,.65)+.19*Note(t-.27*length,246.94,.85)
       +.19*Note(t-.38*length,277.18,.85)+.32*Note(x,329.63,1.35)+.14*Note(x,659.26,2)
       +.28*Note(x,82.41,.7)+.09*Note(x-.21,493.88,2.4);
   }else if(theme==1){
    y=(1.15*lo+.19*mid)*Pow(Sin(PI*u),2)+.18*Note(t,146.83,.48)
      +.15*Note(t-.24*length,440,1.6)+.24*Note(x,587.33,1.7)+.16*Note(x,220,.75)
      +.095*Note(x-.19,880,2.1)+.09*Note(x-.39,587.33,2);
   }else{
    double rev=Min(1,u/.52);
    phase+=(41+53*rev*rev-29/(1+Exp(-90*(u-.53))))/rate;
    y=(.2+.65*rev)*Exp(-Max(x,0)*2.5)*(.48*Sinus(phase)+.23*Sinus(2*phase)+.13*Sinus(3*phase)+.45*lo+.13*mid)
       +.34*Note(x,130.81,.95)+.19*Note(x,196,1.25)+.1*Note(x+.09,392,1.4);
   }
   if(i>rate/5)y+=.13*samples[i-rate/5];
   y*=Min(1,t/.16)*Pow(Min(1,(length-t)/.55),2);
   samples[i]=y;peak=Max(peak,Abs(y));
  }
  using(var w=new BinaryWriter(File.Create(path))){
   w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);
   w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(n*2);
   foreach(double v in samples)w.Write((short)(v*14500/peak));
  }
 }
}
"@
foreach($i in 0..2){foreach($s in 3,5){[HubSound]::Render("$PSScriptRoot\Intro-$i-$s.wav",$i,$s)}}
