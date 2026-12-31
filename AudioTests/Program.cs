using DriftFlight.CarX;
using FMODUnity;
using KSL.API;

var channels=RuntimeManager.CoreSystem.Channels;
void Check(bool success,string label){
    if(!success)throw new Exception(label);
    Console.WriteLine("PASS: "+label);
}
void Level(Channel ch,float expected,string label){
    Check(ch.Playing&&Math.Abs(ch.Volume-expected)<.0001f,label);
}
void Slide(string label,float value){
    Kino.UI.Edits.Add(label,value);
    FlightAudioMix.Draw();
    if(Kino.UI.Edits.Count!=0)throw new Exception("Missing slider "+label);
}
var defaults=new[]{1f,.8f,1f,1f,.85f,.65f,.8f};
FlightAudioMix.Load();
foreach(var bus in Enum.GetValues<AudioBus>())
    Check(Math.Abs(FlightAudioMix.Apply(bus,1)-.65f*defaults[(int)bus])<.0001f,"Default "+bus);
Slide("Master FlightX volume",100);
var folder=FmodJetAudio.OverrideFolder;
Directory.CreateDirectory(folder);
try{
    foreach(var sound in "idle roar burner wind start stop prop rotor pass prop_pass warning lock gun missile crash impact flare".Split(' '))
        File.WriteAllBytes(Path.Combine(folder,sound+".wav"),Array.Empty<byte>());
    using var own=new FmodJetAudio();
    using var other=new FmodJetAudio("jet",true);
    using var fx=new FmodJetAudio();
    own.Start();
    own.Update(1,286,true,false,false,1);
    var local=channels.Single(c=>c.Name=="burner");
    var wind=channels.Single(c=>c.Name=="wind");
    var start=channels.Single(c=>c.Name=="start");
    Level(local,.34f*.8f,"Local afterburner");
    Level(start,.65f*.8f,"Local start");
    Level(wind,.34f*.65f,"Wind independent of engine");
    other.Start();
    other.Update(1,286,true,false,false,3,0);
    var remote=channels.Last(c=>c.Name=="burner");
    var stop=channels.Last(c=>c.Name=="stop");
    Level(remote,.34f,"Remote aircraft at zero distance");
    Level(stop,.65f,"Remote stop");
    other.Update(1,286,true,false,false,3,MathF.Sqrt(1200));
    Level(remote,.17f,"Remote distance attenuation");
    Slide("Your engine",0);
    Level(local,0,"Mute active local loop");
    Level(start,0,"Mute active startup");
    Level(remote,.17f,"Local mute preserves remote engine");
    Slide("Other players' engines",0);
    Level(remote,0,"Mute active remote loop");
    Level(stop,0,"Mute active remote shutdown");
    other.Pass(20,300,0);other.Pass(10,300,0);other.Pass(13,300,0);
    var pass=channels.Single(c=>c.Name=="pass");
    float full=pass.Volume;
    Check(full>.8f,"Fast pass audible with engines muted");
    Slide("Flybys",40);
    Level(pass,full*.4f,"Adjust in-progress flyby");
    Slide("Wind and aerodynamic effects",20);
    Level(wind,.34f*.2f,"Adjust active wind");
    fx.SetLock(true);
    var tone=channels.Last();
    fx.Play("warning",.5f);
    var warn=channels.Last();
    foreach(string sound in new[]{"gun","missile","flare","impact","crash"}){
        fx.Play(sound,.5f);
        Level(channels.Last(),.425f,sound+" uses weapons level");
    }
    var blast=channels.Last();
    Slide("Weapons and explosions",60);
    Level(blast,.3f,"In-progress explosion");
    Level(warn,.4f,"Weapons preserve warnings");
    Slide("Cockpit warnings",25);
    Level(warn,.125f,"Missile warning");
    Level(tone,.19f*.25f,"Continuous lock tone");
    Slide("Master FlightX volume",50);
    Level(tone,.19f*.25f*.5f,"Master applied once to lock");
    Level(blast,.15f,"Master applied once to weapons");
    Level(pass,full*.2f,"Master applied once to flyby");
    Check(Kino.Prefs.Saved.Count==7,"Separate preferences");
    Slide("Master FlightX volume",0);
    Check(channels.All(c=>c.Volume==0),"All channels silent immediately");
    Slide("Master FlightX volume",100);
    Level(blast,.3f,"Recover original sound level");
    var saved=Kino.Prefs.Saved.ToArray();
    Kino.Prefs.Saved.Clear();
    FlightAudioMix.Load();
    Level(blast,.425f*.65f,"Missing preference uses default");
    foreach(var entry in saved)Kino.Prefs.Saved.Add(entry.Key,entry.Value);
    FlightAudioMix.Load();
    Level(blast,.3f,"Saved level restored");
    Level(local,0,"Saved mute restored");
    Kino.Prefs.Saved["fx183_volume_Weapons"]=float.NaN;
    Kino.Prefs.Saved["fx183_volume_Warnings"]=120;
    Kino.Prefs.Saved["fx183_volume_Wind"]=-5;
    FlightAudioMix.Load();
    Level(blast,.425f,"Invalid number recovers default");
    Level(tone,.19f,"Cap high stored value");
    Level(wind,0,"Cap negative stored value");
    Kino.UI.Reset=true;
    FlightAudioMix.Draw();
    Kino.UI.Reset=false;
    FlightAudioMix.Load();
    Level(local,.34f*.8f*.65f,"Reset persisted");
    Level(remote,.17f*.65f,"Reset retains distance");
    Slide("Master FlightX volume",100);
    using var rotor=new FmodJetAudio("rotor",true);
    rotor.Start();
    rotor.Update(1,0,false,false,false,2);
    Level(channels.Last(c=>c.Name=="rotor"),.68f,"Remote helicopter");
    using var prop=new FmodJetAudio("prop");
    prop.Start();
    prop.Update(1,0,false,false,true,2);
    Level(channels.Last(c=>c.Name=="prop"),.47f*.8f*.65f,"Local prop cockpit");
    rotor.Pass(20,300,0);rotor.Pass(10,300,0);rotor.Pass(13,300,0);
    using var saucer=new FmodJetAudio("ufo",true);
    saucer.Start();
    int passes=channels.Count(c=>c.Name=="pass");
    saucer.Pass(192,1500,0,true);saucer.Pass(170,1500,0,true);saucer.Pass(174,1500,0,true);
    Check(channels.Count(c=>c.Name=="pass")==passes+1,"UFO warp flyby reaches 170 metres");
    Slide("Flybys",0);
    Level(channels.Last(c=>c.Name=="pass"),0,"Warp flyby slider");
    Level(channels.Last(c=>c.Name=="prop_pass"),0,"Rotor flyby slider");
    FmodJetAudio.SetEnabled(false);
    Slide("Your engine",95);
    Check(channels.All(c=>!c.Playing||c.Volume==0),"Sound toggle overrides sliders");
    FmodJetAudio.SetEnabled(true);
    own.Update(1,286,true,false,false,2);
    Level(local,.34f*.95f,"Re-enable keeps slider levels");
    Check(!blast.Playing&&!tone.Playing&&!pass.Playing,"Mute stops old effects");
}finally{
    Directory.Delete(UnityEngine.Application.persistentDataPath,true);
}
Check(channels.All(c=>!c.Playing),"All test channels released");
