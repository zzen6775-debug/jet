using UnityEngine;
using UnityEngine.UI;

public partial class Sortie {
 InputField callSign,passcode,repeat;
 bool registering,working;
 int chosen,guide=-1;
 string notice="";
 readonly Texture2D[] faces=new Texture2D[9],cards=new Texture2D[5];
 static PilotStore.Profile SignedIn=>PilotStore.Current;
 static string LocalName=>SignedIn==null?"游客":SignedIn.name;
 static int Portrait=>SignedIn==null?8:Mathf.Clamp(SignedIn.portrait,0,7);
 static string ShortName(int max)=>LocalName.Length<=max?LocalName:LocalName.Substring(0,max-1)+"…";
 void PilotSetup(){
    callSign=TextEntry(12);
    passcode=TextEntry(64);repeat=TextEntry(64);
    foreach(var f in new[]{passcode,repeat}){
        f.inputType=InputField.InputType.Password;f.asteriskChar='*';
    }
    for(int i=0;i<faces.Length;i++)faces[i]=Helmet(i);
 }
 Texture2D Helmet(int k){
    string[] suits={"19A7AB","FF6D34","2065C9","8658CB","D73B5E","E8A726","58925A","CBDADD","526980"};
    string[] lenses={"FFB82D","50E9EF","72D6FF","FDA7ED","FBE998","53EAD3","F2AD65","FF6643","BFD4DF"};
    Color suit=Hex(suits[k]),glass=Hex(lenses[k]),black=Hex("091934"),white=Hex("FDF9E5"),plate=k==7?deep:white;
    var tx=new Texture2D(32,32,TextureFormat.RGBA32,false);tx.filterMode=FilterMode.Point;
    void B(int x,int y,int w,int h,Color c){
        for(int u=x;u<x+w;u++)for(int v=y;v<y+h;v++)tx.SetPixel(u,31-v,c);
    }
    B(0,0,32,32,Color.Lerp(deep,suit,.33f));
    for(int i=0;i<8;i++)B(i*4,0,4,32-4*i,Color.Lerp(deep,suit,.51f));
    B(3,28,26,4,black);B(7,25,18,5,black);B(5,28,22,4,suit);
    B(9,27,14,5,black);B(11,28,10,4,greySteel);B(13,29,6,3,black);
    B(10,3,12,24,black);B(7,5,18,19,black);B(5,9,22,11,black);
    B(8,7,16,16,suit);B(10,5,12,4,plate);B(8,8,16,4,plate);
    if(k%4==0)B(14,5,4,7,suit);
    if(k%4==1)for(int n=0;n<3;n++){B(10+n*2,6+n*2,3,2,suit);B(19-n*2,6+n*2,3,2,suit);}
    if(k%4==2){B(11,5,2,7,suit);B(19,5,2,7,suit);}
    if(k%4==3){B(10,6,12,2,suit);B(15,5,2,6,suit);}
    B(7,11,18,8,black);B(9,12,14,5,Color.Lerp(black,glass,.45f));
    B(9,12,14,2,glass);B(10,14,6,2,glass);B(11,12,3,2,white);
    B(14,16,4,2,black);B(12,19,8,6,black);B(14,19,4,1,greySteel);
    for(int i=0;i<2;i++){
        int x=i==0?5:24;
        B(x,13,3,6,greySteel);B(x,15,3,2,glass);
        B(9+11*i,19,3,3,plate);B(8+14*i,28,2,4,glass);
        B(13+4*i,21,2,2,greySteel);
    }
    if(k%2==0){B(26,7,1,8,black);B(26,6,1,2,glass);}
    if(k>=4 && k<8){B(7,10,18,2,suit);B(15,6,2,3,glass);}
    tx.Apply();return tx;
 }
 static readonly Color greySteel=Hex("7090AB");
 void SettingsButton(){
    var r=new Rect(899,41,310,61);
    RoundBox(r.x+3,r.y+6,r.width,r.height,new Color(0,0,0,.24f));
    RoundBox(r.x,r.y,r.width,r.height,r.Contains(pointer)?Alpha(Hex("123A50"),.96f):Alpha(deep,.86f));
    Box(r.x+20,r.y+3,58,1,Alpha(gold,.72f));
    Pic(faces[Portrait],909,48,47,47,ivory);
    Txt(968,48,ShortName(8),16,false,ivory,true);
    Txt(968,73,SignedIn==null?"GUEST PILOT":"PILOT ONLINE",9,false,mist);
    Box(1119,57,1,29,Alpha(mist,.32f));Txt(1163,55,"设置",17,true,gold,true);
    if(Click(r))panel=3;
  }
 void HideLogin(){
    foreach(var f in new[]{callSign,passcode,repeat}){
        f.DeactivateInputField();f.text="";f.gameObject.SetActive(false);
    }
 }
 void BackSettings(){
    if(working)return;
    if(guide>=0){CloseGuide();return;}
    if(registering){HideLogin();registering=false;notice="";return;}
    HideLogin();notice="";panel=0;
 }
 void ResetProfiles(){
    if(callSign)HideLogin();
    registering=false;notice="";guide=-1;
 }
    void CloseGuide(){
        bool saved=SignedIn!=null?PilotStore.Complete():PilotStore.CompleteGuest();
        if(!saved){notice="未能保存阅读进度，请重试";return;}
        guide=-1;notice="";
        if(guestGuideReturn){guestGuideReturn=false;page=1;panel=0;}
    }
    void EnterLobbyFromTitle(){
        if(SignedIn==null&&!PilotStore.GuestBriefed){
            rookieCoach=true;guestGuideReturn=true;guide=0;panel=3;return;
        }
        page=1;
    }
    string RookieGroundTip(){
        if(!rookieCoach||!crew.Active||crew.Position.y<=0||crew.Carrying||crew.NearJet)return "";
        return "WASD 走向金色标记的飞机  ·  H 可进机库";
    }
 async void Authenticate(){
    if(working)return;
    if(registering && passcode.text!=repeat.text){notice="两次输入的密码不同";return;}
    var name=callSign.text;string secret=passcode.text;
    passcode.text=repeat.text="";notice="";
    working=true;
    var err=await PilotStore.Enter(registering,name,secret,chosen);
    if(!this)return;
    working=false;
    if(err!=""){notice=err;return;}
    HideLogin();LoadOptions();registering=false;
    if(!SignedIn.briefed)guide=0;
 }
 void DrawLoginField(InputField field,int x,int y,int width,string title,string help){
    Txt(x,y,title,16,false,ivory,true);
    if(help!="")Txt(x+95,y,help,14,false,mist);
    field.interactable=!working;field.textComponent.fontSize=Mathf.RoundToInt(18*unit);
    RoundBox(x,y+35,width,44,field.isFocused?Alpha(Hex("16465F"),.97f):Alpha(Hex("0D293D"),.92f));
    Put((RectTransform)field.transform,x,y+35,width,44);
    Box(x+8,y+77,width-16,2,field.isFocused?aqua:Alpha(blue,.9f));
 }
 void Settings(){
    if(guide>=0){Briefing();return;}
    if(registering){RegisterPanel();return;}
    Card(106,78,1068,564,gold,.97f);
    Txt(148,89,"SYSTEM   /   PREFERENCES",10,false,gold,true);
    Stripes(148,121,gold);Txt(193,102,"设置",31,false,ivory,true);
    if(page==2)Txt(304,113,"对局进行中 · 战机会继续飞行",15,false,gold);
    if(Btn(1010,102,126,"返回",false,!working,43)){BackSettings();return;}
    Box(146,169,982,1,Alpha(mist,.22f));Box(638,194,1,400,Alpha(mist,.16f));
    Txt(149,188,"飞行员账号",22,false,ivory,true);
    Txt(457,193,"仅保存在本机",15,false,mist);
    if(SignedIn==null){
        DrawLoginField(callSign,149,245,443,"账号","");
        DrawLoginField(passcode,149,334,443,"密码","");
        Txt(149,425,working?"正在登录…":notice,15,false,coral);
        if(Btn(149,470,443,"登录",true,!working) || (!working && Input.GetKeyDown(KeyCode.Return)))Authenticate();
        if(Btn(149,532,443,"创建账号",false,!working)){registering=true;HideLogin();notice="";chosen=0;}
    }else{
        Pic(faces[Portrait],149,261,110,110,Color.white);
        Txt(284,274,LocalName,21,false,ivory,true);
        Txt(284,322,"已登录",16,false,aqua);
        Box(149,403,435,1,blue);
        Txt(149,429,"音量、灵敏度和指引进度随账号保存。",16,false,mist);
        Txt(149,461,"登出后仍可使用游客身份继续游戏。",16,false,mist);
        if(Btn(149,532,443,"登出账号",false,!working)){PilotStore.SignOut();LoadOptions();notice="";}
    }
    Txt(690,188,"声音、显示与控制",22,false,ivory,true);
    for(int i=0;i<2;i++){
        int y=236+i*47;
        Txt(690,y+5,i==0?"游戏音量":"鼠标灵敏度",17,false,ivory);
        Txt(989,y+5,(i==0?master:sensitivity).ToString("P0"),17,true,aqua,true);
        bool minus=Btn(865,y,56,"−",false,true,40),plus=Btn(1071,y,56,"+",false,true,40);
        if(minus||plus){
            float d=minus?-.1f:.1f;
            if(i==0){master=Mathf.Clamp01(master+d);AudioListener.volume=master;PlayerPrefs.SetFloat(PilotStore.Preference("Volume"),master);}
            else{sensitivity=Mathf.Clamp(sensitivity+d,.3f,2);PlayerPrefs.SetFloat(PilotStore.Preference("Mouse"),sensitivity);}
            PlayerPrefs.Save();
        }
    }
    Txt(690,335,"显示缩放",17,false,ivory);Txt(989,335,uiScale.ToString("P0"),17,true,aqua,true);
    bool shrink=Btn(865,330,56,"−",false,true,40),grow=Btn(1071,330,56,"+",false,true,40);
    if(shrink||grow){uiScale=Mathf.Clamp(uiScale+(grow?.1f:-.1f),.8f,1f);PlayerPrefs.SetFloat(PilotStore.Preference("UiScale"),uiScale);PlayerPrefs.Save();}
    Txt(690,382,"显示模式",17,false,ivory);
    if(Btn(909,377,104,"全屏",fullscreen,true,40))SetFullscreenOption(true);
    if(Btn(1021,377,104,"窗口",!fullscreen,true,40))SetFullscreenOption(false);
    Txt(690,429,"Y 轴反转",17,false,ivory);
    if(Btn(997,424,130,invertY?"已开启":"关闭",invertY,true,40)){invertY=!invertY;PlayerPrefs.SetInt(PilotStore.Preference("InvertY"),invertY?1:0);PlayerPrefs.Save();}
    Txt(690,476,"弹射键",17,false,ivory);
    if(Btn(997,471,130,EjectKeyName,false,true,40)){ejectSlot=(ejectSlot+1)%ejectKeyChoices.Length;PlayerPrefs.SetInt(PilotStore.Preference("EjectSlot"),ejectSlot);PlayerPrefs.Save();}
    Box(690,516,437,1,Alpha(mist,.20f));
    if(Btn(690,526,437,"新手指引    /    5 页",false,!working,40)){HideLogin();guide=0;notice="";}
    if(page==2){
        if(Btn(690,572,437,Host?"结束房间并返回主界面":"离开房间并返回主界面",false,!working))Reload();
    }else if(Btn(690,572,437,"返回主界面",false,!working))BackSettings();
 }
 void RegisterPanel(){
    Card(106,63,1068,594,gold,.97f);
    Txt(149,76,"NEW PILOT   /   LOCAL ONLY",10,false,gold,true);
    Stripes(149,106,gold);Txt(194,89,"创建账号",29,false,ivory,true);
    if(Btn(997,87,132,"返回登录",false,!working,44)){BackSettings();return;}
    Box(149,157,980,1,blue);
    Txt(149,181,"选择头像",19,false,ivory,true);
    for(int i=0;i<8;i++){
        int x=149+i%4*111,y=241+i/4*113;
        var hit=new Rect(x,y,98,98);
        Box(x,y,98,98,i==chosen?gold:hit.Contains(pointer)?aqua:blue);
        Pic(faces[i],x+4,y+4,90,90,Color.white);
        if(i==chosen)Box(x+32,y+93,34,5,gold);
        if(Click(hit,!working))chosen=i;
    }
    Txt(149,488,"本机账号   /   不跨设备同步",16,false,aqua,true);
    Txt(149,529,"请使用游戏专用密码。",16,false,mist);
    Txt(149,563,"创建成功后自动登录，进入首次飞行指引。",16,false,mist);
    DrawLoginField(callSign,644,181,485,"账号","2 至 12 个字符");
    DrawLoginField(passcode,644,279,485,"密码","8 至 64 个字符");
    DrawLoginField(repeat,644,377,485,"确认密码","");
    Txt(644,474,working?"正在创建…":notice,16,false,coral);
    if(Btn(644,538,485,"创建并登录",true,!working,54)||(!working&&Input.GetKeyDown(KeyCode.Return)))Authenticate();
 }
}
