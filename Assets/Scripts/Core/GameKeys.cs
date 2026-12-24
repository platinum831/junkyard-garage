using System;
using System.Collections.Generic;
using UnityEngine;
using K=UnityEngine.KeyCode;

namespace JunkyardGarage {
 public static class GameKeys {
    public struct ActionKey {
        public K key;
        public string name;
        public ActionKey(K k,string n){key=k;name=n;}
    }
    public static readonly string[] Tabs={"On foot","Driving & equipment","Workshop","General"};
    public static readonly List<ActionKey>[] Groups={new List<ActionKey>(),new List<ActionKey>(),new List<ActionKey>(),new List<ActionKey>()};
    const string Pref="JG.keyboard.v1.";
    static readonly Dictionary<K,K>[] maps={new Dictionary<K,K>(),new Dictionary<K,K>(),new Dictionary<K,K>(),new Dictionary<K,K>()};
    public static bool editing;
    public static int layout;
    static bool changed;
    static int blockedFrame=-1;
    static GameKeys(){
        void Add(int group,K key,string name){Groups[group].Add(new ActionKey(key,name));}
        for(int i=0;i<3;i++){
            Add(i,K.W,i==1?"Accelerate":"Forward"); Add(i,K.S,i==1?"Brake / reverse":"Backward");
            Add(i,K.A,i==1?"Steer left":"Move left");Add(i,K.D,i==1?"Steer right":"Move right");
            Add(i,K.F,i==2?"Resume work / drive out":"Enter / leave vehicle");
            Add(i,K.E,i==2?"Engine stand action":"Interact");
            Add(i,K.Tab,i==2?"Tool belt":"Job board");
            
            Add(i,K.Space,i==2?"Diagnostic test":i==1?"Handbrake":"Jump");
            Add(i,K.G,i==2?"Move engine hoist":"Service bay");
            Add(i,K.B,i==2?"Body repair":"Business desk");
            Add(i,K.M,i==2?"Air compressor / measure":"County map");
            Add(i,K.F5,i==2?"Save panel progress":"Quick save");
            Add(i,K.LeftArrow,i==2?"Left / adjust left":"Left alternate");
            Add(i,K.RightArrow,i==2?"Right / adjust right":"Right alternate");
            if(i!=2){Add(i,K.UpArrow,"Forward alternate");Add(i,K.DownArrow,"Reverse alternate");}
        }
        Add(0,K.LeftShift,"Sprint");Add(0,K.RightShift,"Sprint alternate");
        Add(1,K.V,"Winch vehicle / release");Add(1,K.U,"Winch ground anchor");Add(1,K.H,"Reel winch");
        Add(1,K.C,"Change camera");Add(1,K.J,"Hitch trailer");Add(1,K.L,"Load / deliver");Add(1,K.R,"Cancel race");
        Add(1,K.PageUp,"Raise dump bed");Add(1,K.PageDown,"Lower dump bed");
        Add(1,K.Return,"Send truck");Add(1,K.KeypadEnter,"Send truck alternate");
        Add(1,K.Keypad8,"Raise boom / bed");Add(1,K.Keypad2,"Lower boom / bed");
        Add(1,K.Keypad6,"Tilt out");Add(1,K.Keypad4,"Tilt in");Add(1,K.Keypad9,"Extend");Add(1,K.Keypad7,"Retract");
        Add(1,K.Keypad3,"Push");Add(1,K.Keypad1,"Pull");Add(1,K.Keypad5,"Scoop");Add(1,K.Keypad0,"Dump bucket");
        Add(2,K.UpArrow,"Forward alternate");Add(2,K.DownArrow,"Backward alternate");
        Add(2,K.LeftShift,"Reach up");Add(2,K.LeftControl,"Crouch");
        Add(2,K.Alpha1,"Ratchet / point 1");Add(2,K.Alpha2,"Impact / point 2");Add(2,K.Alpha3,"Torque / point 3");Add(2,K.Alpha4,"Glass grip / point 4");
        Add(2,K.R,"Return tool / paint color");Add(2,K.Q,"Parts rack / assembly");Add(2,K.X,"Socket size / turn engine");
        Add(2,K.Y,"Extension / impact mode");Add(2,K.V,"Torque setting / move stand");Add(2,K.T,"Engine stand / blend");
        Add(2,K.P,"Engine exchange");Add(2,K.L,"Hoist hook");Add(2,K.K,"Pit stop");
        Add(2,K.J,"Floor jack");Add(2,K.N,"Jack release / next panel");Add(2,K.U,"Jack stands");
        Add(2,K.I,"Select fluid");Add(2,K.Z,"Drain fluid");Add(2,K.C,"Fill fluid");
        Add(2,K.F6,"Paint");Add(2,K.F7,"Diagnostics");Add(2,K.F8,"Frame rack");Add(2,K.F9,"Panel gaps");
        Add(2,K.Return,"Finish tutorial");Add(2,K.Alpha0,"Connect / retract hose");
        Add(3,K.Escape,"Pause / back");Add(3,K.F11,"Display mode");Add(3,K.F12,"Screenshot");Add(3,K.F10,"Screenshot tour");
        Reload();
    }
    // Keep the player's preferred bindings separate from temporary layout substitutions.
    static readonly Dictionary<K,K>[] preferred={new Dictionary<K,K>(),new Dictionary<K,K>(),new Dictionary<K,K>(),new Dictionary<K,K>()};
    static readonly HashSet<K> common=new HashSet<K>{
        K.Escape,K.Minus,K.Equals,K.Backspace,K.Tab,K.LeftBracket,K.RightBracket,K.Backslash,
        K.CapsLock,K.Semicolon,K.Quote,K.Return,K.LeftShift,K.RightShift,K.Comma,K.Period,K.Slash,
        K.LeftControl,K.RightControl,K.LeftAlt,K.RightAlt,K.Space
    };
    public static bool Present(K k){
        if(common.Contains(k)||(k>=K.A&&k<=K.Z)||(k>=K.Alpha0&&k<=K.Alpha9))return true;
        if(k>=K.Keypad0&&k<=K.KeypadEquals)return layout<2&&k!=K.KeypadEquals;
        if(k>=K.F1&&k<=K.F12||k==K.BackQuote||k==K.Print||k==K.Home||k==K.End)return layout<4;
        if(k==K.Delete||k==K.PageDown||k==K.PageUp||k>=K.UpArrow&&k<=K.LeftArrow)return layout<5;
        if(k==K.Numlock)return layout<2;
        if(k==K.Menu)return layout==0||layout==2||layout==5;
        return (layout==0||layout==2)&&(k==K.Insert||k==K.ScrollLock||k==K.Pause||k==K.Break);
    }
    static K Substitute(K k){
        if(k>=K.Keypad0&&k<=K.Keypad9)return K.Alpha0+(k-K.Keypad0);
        if(k>=K.F5&&k<=K.F9)return K.Alpha5+(k-K.F5);
        switch(k){
            case K.KeypadEnter:return K.Backslash;
            case K.PageUp:return K.RightBracket;
            case K.PageDown:return K.LeftBracket;
            case K.F10:return K.RightAlt;
            case K.F11:return K.RightControl;
            case K.F12:return K.Backspace;
            case K.UpArrow:return K.I;
            case K.DownArrow:return K.K;
            case K.LeftArrow:return K.J;
            case K.RightArrow:return K.L;
            default:return K.None;
        }
    }
    public static int SelectLayout(int index){
        layout=Mathf.Clamp(index,0,5);
        changed=false;
        int count=0;
        foreach(var map in maps)map.Clear();
        // First protect every usable custom key. Global shortcuts must work in all three modes.
        var all=new HashSet<K>();
        for(int i=0;i<4;i++)foreach(var pair in preferred[i])
            if(Present(pair.Value))all.Add(pair.Value);
        for(int i=3;i>=0;i--){
            var busy=i==3?all:new HashSet<K>(maps[3].Values);
            foreach(var a in Groups[i]){
                K k=preferred[i][a.key];
                if(Present(k)){maps[i][a.key]=k;busy.Add(k);changed|=k!=a.key;}
            }
            // Reserve direct equivalents before allocating less obvious fallbacks.
            for(int pass=0;pass<2;pass++)foreach(var a in Groups[i]){
                if(maps[i].ContainsKey(a.key))continue;
                K candidate=i==1&&a.key==K.F5?K.Minus:Substitute(preferred[i][a.key]);
                if(pass==0&&(!Present(candidate)||busy.Contains(candidate)))continue;
                if(pass==1){
                    candidate=K.None;
                    foreach(char c in "UIKOPTYZXCVBNMHJQLERFGWASD1234567890-=[];,. /"){
                        K option=(K)char.ToLowerInvariant(c);
                        if(Present(option)&&!busy.Contains(option)){candidate=option;break;}
                    }
                    if(candidate==K.None)foreach(K option in common)if(!busy.Contains(option)){candidate=option;break;}
                }
                maps[i][a.key]=candidate;busy.Add(candidate);count++;changed=true;
            }
        }
        return count;
    }
    public static void Reload(){
        changed=false;
        layout=Mathf.Clamp(PlayerPrefs.GetInt(Pref+"size",0),0,5);
        for(int i=0;i<4;i++){
            maps[i].Clear();
            foreach(var a in Groups[i]){
                var key=(K)PlayerPrefs.GetInt(Pref+i+"."+a.key,(int)a.key);
                preferred[i][a.key]=key;
            }
        }
        SelectLayout(layout);
    }
    public static void Save(){
        PlayerPrefs.SetInt(Pref+"size",layout);
        for(int i=0;i<4;i++)foreach(var pair in preferred[i])PlayerPrefs.SetInt(Pref+i+"."+pair.Key,(int)pair.Value);
        PlayerPrefs.Save();
    }
    public static void Defaults(){changed=false;for(int i=0;i<4;i++)foreach(var a in Groups[i])preferred[i][a.key]=a.key;SelectLayout(layout);}
    public static K Bound(int group,K k){
        if(maps[3].TryGetValue(k,out var global))return global;
        return maps[group].TryGetValue(k,out var key)?key:k;
    }
    public static int Index(int group,K physical){
        for(int i=0;i<Groups[group].Count;i++)if(Bound(group,Groups[group][i].key)==physical)return i;
        return -1;
    }
    public static string Assign(int group,K action,K physical){
        if(!Present(physical))return "That key is missing from this layout.";
        if(group!=3&&Index(3,physical)>=0)return "Reserved by General. Change that binding first.";
        K previous=Bound(group,action);
        if(previous==physical)return "Already assigned.";
        // Swap preferences as well as effective keys, even when a temporary key is involved.
        K original=preferred[group][action];
        for(int i=group==3?0:group;i<=(group==3?3:group);i++)
            foreach(var a in Groups[i])if(preferred[i][a.key]==physical)preferred[i][a.key]=original;
        preferred[group][action]=physical;
        SelectLayout(layout);
        return "Assigned "+Name(physical)+". Occupied keys swap automatically.";
    }
    public static string Name(K key){
        string s=key.ToString();
        if(s.StartsWith("Alpha"))return s.Substring(5);
        if(s.StartsWith("Keypad"))return "Num "+s.Substring(6);
        switch(key){
            case K.Escape:return "Esc";case K.Return:return "Enter";case K.LeftControl:return "L Ctrl";case K.RightControl:return "R Ctrl";
            case K.LeftShift:return "L Shift";case K.RightShift:return "R Shift";case K.LeftAlt:return "L Alt";case K.RightAlt:return "R Alt";
            case K.BackQuote:return "`";case K.Minus:return "-";case K.Equals:return "=";case K.Backslash:return "\\";
            case K.LeftBracket:return "[";case K.RightBracket:return "]";case K.Comma:return ",";case K.Period:return ".";
            case K.Quote:return "'";case K.Semicolon:return ";";case K.Slash:return "/";
        }
        return s.Replace("Arrow","");
    }
    public static void Close(){editing=false;blockedFrame=Time.frameCount;}
    static int Context=>GameManager.Instance?GameManager.Instance.KeyContext:0;
    public static bool Held(K k)=>!editing&&blockedFrame!=Time.frameCount&&Input.GetKey(Bound(Context,k));
    public static bool Down(K k)=>!editing&&blockedFrame!=Time.frameCount&&Input.GetKeyDown(Bound(Context,k));
    public static string Hint(string text,int group){
        if(!changed||string.IsNullOrEmpty(text))return text;
        return System.Text.RegularExpressions.Regex.Replace(text,@"(?<![\w$])(?:Page Up|Page Down|WASD|[A-Z]|F(?:[5-9]|1[012])|Tab|Space|Esc|Shift|Ctrl|Enter)(?!\w)",m=>{
            if(m.Value=="WASD"){
                string keys="";
                foreach(K k in new[]{K.W,K.A,K.S,K.D})keys+=Name(Bound(group,k))+" ";
                return keys=="W A S D "?m.Value:keys.TrimEnd();
            }
            string token=m.Value=="Page Up"?"PageUp":m.Value=="Page Down"?"PageDown":m.Value=="Esc"?"Escape":m.Value=="Shift"?"LeftShift":m.Value=="Ctrl"?"LeftControl":m.Value=="Enter"?"Return":m.Value;
            if(!Enum.TryParse(token,out K original))return m.Value;
            K k2=Bound(group,original);
            return k2==original?m.Value:Name(k2);
        });
    }
 }
}
