using UnityEngine;
using K=UnityEngine.KeyCode;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    internal int KeyContext=>onLift!=null?2:driving||haul>=0?1:0;
    static readonly string[] Sizes={"100%   Full size","96%   Compact full","80%   Tenkeyless","75%   Compact","65%   Arrows","60%   Minimal"};
    int bindGroup,bindPage,chosen=-1;
    bool sizesOpen,showDefaults;
    string bindingNote="";
    void Start(){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-keyboard-controls")>=0){
            OpenHowToPlay();
            OpenKeys();
        }
    }
    public void OpenKeys(){
        GameKeys.editing=true;
        bindGroup=KeyContext;bindPage=0;chosen=-1;sizesOpen=showDefaults=false;bindingNote="";
        UI.HideGuide();
    }
    void LeaveKeys(bool apply){
        if(apply)GameKeys.Save();else GameKeys.Reload();
        GameKeys.Close();
        if(Mode==GameMode.HowToPlay)UI.ShowMode(Mode);
    }
    void SendKey(K key){
        if(chosen<0){
            int i=GameKeys.Index(bindGroup,key);
            if(i>=0){chosen=i;bindPage=i/12;}
            else bindingNote="Choose an action below first.";
            return;
        }
        var action=GameKeys.Groups[bindGroup][chosen];
        bindingNote=GameKeys.Assign(bindGroup,action.key,key);
        chosen=-1;
    }
    static readonly K[] physicalKeys=(K[])System.Enum.GetValues(typeof(K));
    void ReadKeyboard(){
        if(chosen<0){
            if(Input.GetKeyDown(K.Escape)){
                if(sizesOpen||showDefaults){sizesOpen=showDefaults=false;return;}
                LeaveKeys(false);
            }
            return;
        }
        foreach(K k in physicalKeys){
            if(k<=K.None||k>=K.Mouse0||k==K.LeftWindows||k==K.RightWindows||k==K.LeftCommand||k==K.RightCommand)continue;
            if(Input.GetKeyDown(k)){SendKey(k);return;}
        }
    }
    void DrawKeyboard(){
        if(label==null)label=new GUIStyle(GUI.skin.label){wordWrap=true,padding=new RectOffset()};
        Block(0,0,Screen.width,Screen.height,Ink);
        float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*scale)/2,(Screen.height-900*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        TextAt(45,16,480,"Keyboard controls",32,Ivory,50);
        TextAt(890,21,165,"KEYBOARD SIZE",16,Fog);
        if(Btn(1050,16,342,Sizes[GameKeys.layout]+"     v")){sizesOpen=!sizesOpen;chosen=-1;showDefaults=false;}
        GUI.enabled=!sizesOpen;
        for(int i=0;i<4;i++){
            if(Btn(46+338*i,78,330,GameKeys.Tabs[i],i==bindGroup)){
                bindGroup=i;chosen=-1;bindPage=0;bindingNote="";showDefaults=false;
            }
        }
        var list=GameKeys.Groups[bindGroup];
        int layout=GameKeys.layout;
        bool full=layout==0,compact=layout==1,ten=layout==2,nav=layout==3||layout==4;
        float unit=full?58:compact?65:ten?72:nav?80:87;
        float start=(1440-unit*(full?23:compact?20:ten?18.5f:nav?16:15))*.5f;
        float y0=layout>=4?159:134;
        void Cap(float x,int y,K k,float w=1,string title=null,float height=1){
            Rect r=new Rect(start+x*unit,y0+46*y,unit*w-4,42+46*(height-1));
            bool active=k!=K.None&&GameKeys.Index(bindGroup,k)>=0;
            bool selected=chosen>=0&&GameKeys.Bound(bindGroup,list[chosen].key)==k;
            bool hover=GUI.enabled&&k!=K.None&&r.Contains(Event.current.mousePosition);
            bool held=k!=K.None&&Input.GetKey(k);
            Color color=selected?Orange:held||hover?Sea:active?new Color32(41,93,94,255):Slate;
            Block(r.x,r.y,r.width,r.height,color);
            label.alignment=TextAnchor.MiddleCenter;label.normal.textColor=selected||held||hover?Ink:active?Ivory:Fog;
            string caption=title??GameKeys.Name(k);
            label.fontSize=caption.Length>5?13:17;
            GUI.Label(r,caption,label);
            if(k!=K.None&&GUI.Button(r,GUIContent.none,GUIStyle.none)){SendKey(k);GUIUtility.ExitGUI();}
        }
        int row=layout>=4?0:1;
        if(row==1){
            Cap(0,0,K.Escape);
            for(int j=0;j<12;j++)Cap((full||ten?2+j+j/4*.5f:1+j),0,K.F1+j);
            if(full||ten){Cap(15.5f,0,K.Print,1,"Prt");Cap(16.5f,0,K.ScrollLock,1,"Scr");Cap(17.5f,0,K.Pause);}
            else {Cap(13,0,K.Print,1,"Prt");Cap(14,0,K.Delete);Cap(15,0,K.Home);}
        }
        Cap(0,row,row==0?K.Escape:K.BackQuote);
        for(int j=0;j<10;j++)Cap(1+j,row,j==9?K.Alpha0:K.Alpha1+j);
        Cap(11,row,K.Minus);Cap(12,row,K.Equals);Cap(13,row,K.Backspace,2);
        void Letters(string letters,float first,int y){
            for(int j=0;j<letters.Length;j++)Cap(first+j,y,K.A+(letters[j]-'A'));
        }
        Cap(0,row+1,K.Tab,1.5f);Letters("QWERTYUIOP",1.5f,row+1);
        Cap(11.5f,row+1,K.LeftBracket);Cap(12.5f,row+1,K.RightBracket);Cap(13.5f,row+1,K.Backslash,1.5f);
        Cap(0,row+2,K.CapsLock,1.75f,"Caps");Letters("ASDFGHJKL",1.75f,row+2);
        Cap(10.75f,row+2,K.Semicolon);Cap(11.75f,row+2,K.Quote);Cap(12.75f,row+2,K.Return,2.25f);
        Cap(0,row+3,K.LeftShift,2.25f);Letters("ZXCVBNM",2.25f,row+3);
        Cap(9.25f,row+3,K.Comma);Cap(10.25f,row+3,K.Period);Cap(11.25f,row+3,K.Slash);
        bool arrows=nav||compact;
        Cap(12.25f,row+3,K.RightShift,arrows?1.75f:2.75f);
        Cap(0,row+4,K.LeftControl,1.25f);Cap(1.25f,row+4,K.None,1.25f,"Win");Cap(2.5f,row+4,K.LeftAlt,1.25f);
        Cap(3.75f,row+4,K.Space,6.25f);Cap(10,row+4,K.RightAlt,arrows?1:1.25f);
        Cap(arrows?11:11.25f,row+4,K.None,arrows?1:1.25f,"Fn");
        if(!arrows)Cap(12.5f,row+4,K.Menu,1.25f);
        Cap(arrows?12:13.75f,row+4,K.RightControl,arrows?1:1.25f);
        if(full||ten){
            Cap(15.5f,1,K.Insert);Cap(16.5f,1,K.Home);Cap(17.5f,1,K.PageUp,1,"PgUp");
            Cap(15.5f,2,K.Delete);Cap(16.5f,2,K.End);Cap(17.5f,2,K.PageDown,1,"PgDn");
        }
        if(arrows){Cap(15,row,row==0?K.Delete:K.End);Cap(15,row+1,K.PageUp,1,"PgUp");Cap(15,row+2,K.PageDown,1,"PgDn");}
        if(layout!=5){
            float x=arrows?13:15.5f;
            Cap(x+1,row+3,K.UpArrow);Cap(x,row+4,K.LeftArrow);Cap(x+1,row+4,K.DownArrow);Cap(x+2,row+4,K.RightArrow);
        }
        if(full||compact){
            float x=full?19:16;
            Cap(x,1,K.Numlock,1,"Num");Cap(x+1,1,K.KeypadDivide,1,"/");Cap(x+2,1,K.KeypadMultiply,1,"*");Cap(x+3,1,K.KeypadMinus,1,"-");
            for(int j=0;j<9;j++)Cap(x+j%3,4-j/3,K.Keypad1+j,1,(j+1).ToString());
            Cap(x+3,2,K.KeypadPlus,1,"+",2);Cap(x+3,4,K.KeypadEnter,1,"Enter",2);
            Cap(x,5,K.Keypad0,2,"0");Cap(x+2,5,K.KeypadPeriod,1,".");
        }
        TextAt(48,419,1130,chosen>=0?"Press a key or click the keyboard for "+list[chosen].name:bindingNote.Length>0?bindingNote:"Choose an action or a teal key. Assigning an occupied key swaps the two shortcuts.",19,chosen>=0?Orange:Sea,44);
        if(chosen>=0&&Btn(1190,419,200,"Cancel binding"))chosen=-1;
        for(int j=0;j<12;j++){
            int i=bindPage*12+j;if(i>=list.Count)break;
            float x=46+j%2*678,y=475+j/2*48;
            var a=list[i];K key=GameKeys.Bound(bindGroup,a.key);
            Block(x,y,666,42,Slate);
            TextAt(x+15,y+3,445,a.name,18,Ivory);
            if(key!=a.key)TextAt(x+386,y+3,98,"Edited",15,Sea);
            if(Btn(x+485,y,181,chosen==i?"Press key":GameKeys.Name(key),chosen==i)){chosen=i;bindingNote="";showDefaults=false;}
            if(GUI.Button(new Rect(x,y,480,42),GUIContent.none,GUIStyle.none)){chosen=i;bindingNote="";showDefaults=false;}
        }
        int pages=(list.Count+11)/12;
        if(Btn(46,791,112,"Previous",false,bindPage>0)){bindPage--;chosen=-1;}
        TextAt(180,794,86,(bindPage+1)+" / "+pages);
        if(Btn(250,791,110,"Next",false,bindPage+1<pages)){bindPage++;chosen=-1;}
        if(Btn(584,791,280,showDefaults?"Confirm reset all":"Reset all bindings")){
            if(showDefaults){GameKeys.Defaults();bindingNote="Defaults restored. Apply to save.";chosen=-1;}
            showDefaults=!showDefaults;
        }
        if(Btn(886,791,208,"Discard")){LeaveKeys(false);GUIUtility.ExitGUI();}
        if(Btn(1110,791,280,"Apply & back",true)){LeaveKeys(true);GUIUtility.ExitGUI();}
        TextAt(46,848,1340,"Missing keys move automatically. Driving & equipment shows the new bindings. Apply to save.",16,Fog);
        GUI.enabled=true;
        if(sizesOpen){
            Block(1038,59,366,305,Ink);
            for(int i=0;i<Sizes.Length;i++)if(Btn(1050,67+i*48,342,Sizes[i],GameKeys.layout==i)){
                int moved=GameKeys.SelectLayout(i);
                bindingNote=moved==0?"All preferred keys are available.":moved+" shortcuts moved to keys on this keyboard. Apply to save.";
                if(i>=2){bindGroup=1;bindPage=GameKeys.Groups[1].FindIndex(a=>a.key==K.Keypad8)/12;}
                sizesOpen=false;GUIUtility.ExitGUI();
            }
        }
    }
 }
}
