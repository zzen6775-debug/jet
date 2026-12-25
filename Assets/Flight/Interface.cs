using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public partial class Sortie {
 Camera uiCam;
 RectTransform canvas;
 float unit;
 Vector2 pointer;
 readonly List<RawImage> sprites=new List<RawImage>();
 readonly List<Text> labels=new List<Text>();
 readonly List<Image> rounded=new List<Image>();
 int ns,nt,nr,layer;
 Sprite cardSprite;
 Font displayFont;
 readonly Color ivory=Hex("F3F6EE"),mist=Hex("9AB7CD"),coral=Hex("FF795D"),deep=Hex("08172A");
 Texture2D shade,logo,vertical,sheen;
 Texture2D damageVignette;
 InputField joinField,betField,nickField;
 int uiPage=-1;
 float arrive;
 Rect pressed;
 AudioSource fx;
 AudioClip confirm,tickUI;
 static Color Alpha(Color c,float a){c.a=a;return c;}
 T Widget<T>(string name,Transform parent) where T:Component{
    var node=new GameObject(name,typeof(RectTransform));node.layer=5;node.transform.SetParent(parent,false);
    return node.AddComponent<T>();
 }
 AudioClip UIBeep(float pitch,float duration){
    int length=(int)(22050*duration);
    float[] data=new float[length];
    for(int i=0;i<length;i++){
        float t=i/22050f;
        data[i]=.14f*Mathf.Sin(6.283f*pitch*t*(1+t*.6f))*Mathf.Sin(3.142f*i/length)*Mathf.Exp(-t*23);
    }
    var clip=AudioClip.Create("Panel",length,1,22050,false);clip.SetData(data,0);return clip;
 }
 void SetupInterface(){
    font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},26);
    displayFont=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Segoe UI Semibold","Arial Narrow","Arial"},26);
    if(displayFont&&!displayFont.HasCharacter('A'))displayFont=font;
    fx=gameObject.AddComponent<AudioSource>();fx.playOnAwake=false;
    confirm=UIBeep(800,.11f);tickUI=UIBeep(465,.065f);
    var rig=new GameObject("Flight display");
    uiCam=rig.AddComponent<Camera>();uiCam.orthographic=true;uiCam.orthographicSize=5;
    uiCam.clearFlags=CameraClearFlags.Depth;uiCam.cullingMask=1<<5;uiCam.depth=view.depth+10;
    uiCam.allowHDR=false;uiCam.allowMSAA=false;uiCam.useOcclusionCulling=false;
    view.cullingMask&=~(1<<5);
    var c=Widget<Canvas>("Flight instruments",rig.transform);
    c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=uiCam;c.planeDistance=5;
    c.pixelPerfect=false;canvas=c.GetComponent<RectTransform>();
    c.gameObject.AddComponent<GraphicRaycaster>();
    if(!EventSystem.current){var es=new GameObject("UI input");es.AddComponent<EventSystem>();es.AddComponent<StandaloneInputModule>();}
    joinField=TextEntry(48);betField=TextEntry(9);betField.contentType=InputField.ContentType.IntegerNumber;nickField=TextEntry(12);
    shade=GradientTexture(false);vertical=GradientTexture(true);logo=Wordmark();damageVignette=EdgeVignette();
    sheen=new Texture2D(1,128,TextureFormat.RGBA32,false);sheen.wrapMode=TextureWrapMode.Clamp;sheen.filterMode=FilterMode.Bilinear;
    for(int i=0;i<128;i++)sheen.SetPixel(0,i,new Color(1,1,1,Mathf.SmoothStep(0,1,i/127f)));
    sheen.Apply();
 }
 Texture2D GradientTexture(bool upright){
    var tx=new Texture2D(upright?1:128,upright?128:1,TextureFormat.RGBA32,false);
    tx.wrapMode=TextureWrapMode.Clamp;
    for(int i=0;i<128;i++){
        float r=i/127f;
        tx.SetPixel(upright?0:i,upright?i:0,Alpha(Color.white,1-Mathf.SmoothStep(0,1,r)));
    }
    tx.Apply();return tx;
 }
 Texture2D EdgeVignette(){
    int w=160,h=90;var tx=new Texture2D(w,h,TextureFormat.RGBA32,false);tx.wrapMode=TextureWrapMode.Clamp;tx.filterMode=FilterMode.Bilinear;
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
        float nx=x/(w-1f)*2f-1f,ny=y/(h-1f)*2f-1f;
        float border=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.58f,1.02f,Mathf.Max(Mathf.Abs(nx),Mathf.Abs(ny))));
        float corner=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.72f,1.25f,Mathf.Sqrt(nx*nx+ny*ny)));
        tx.SetPixel(x,y,new Color(1f,1f,1f,Mathf.Clamp01(border*.82f+corner*.28f)));
    }
    tx.Apply();return tx;
 }
 Texture2D Wordmark(){
    var tx=new Texture2D(180,56,TextureFormat.RGBA32,false);tx.filterMode=FilterMode.Point;
    for(int y=0;y<56;y++)for(int x=0;x<180;x++){
        int u=x-(y/4);bool solid=false;
        if(y>=4&&y<52){
            if(u>=2&&u<53)solid=(y>39&&u>=15)||(u>=37&&y>10)||(u<18&&y>=10&&y<26)||(y<17&&u>=7&&u<47);
            if(u>=58&&u<108)solid=u<74||y<16||y>=40||(y>=22&&y<34&&u<102);
            if(u>=113&&u<165)solid=y>=40||u>=130&&u<147;
        }
        tx.SetPixel(x,y,solid?Color.white:Color.clear);
    }
    tx.Apply();return tx;
 }
 InputField TextEntry(int count){
    var bg=Widget<RawImage>("Input",canvas);bg.color=new Color(0,0,0,0);
    var field=bg.gameObject.AddComponent<InputField>();field.targetGraphic=bg;
    field.transition=Selectable.Transition.None;
    var t=Widget<Text>("Entry",bg.transform);t.font=font;t.color=ivory;t.supportRichText=false;
    t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;
    t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;
    t.rectTransform.offsetMin=new Vector2(10,0);t.rectTransform.offsetMax=new Vector2(-10,0);
    field.textComponent=t;field.characterLimit=count;field.customCaretColor=true;field.caretColor=gold;
    field.gameObject.SetActive(false);return field;
 }
 void Put(RectTransform r,float x,float y,float w,float h,float degrees=0){
    if(!r.gameObject.activeSelf)r.gameObject.SetActive(true);
    if(r.GetSiblingIndex()!=layer)r.SetSiblingIndex(layer);
    layer++;
    r.anchoredPosition=new Vector2(x+w*.5f-640,360-y-h*.5f)*unit;
    r.sizeDelta=new Vector2(w,h)*unit;
    r.localRotation=Quaternion.Euler(0,0,-degrees);
 }
 void Pic(Texture tex,float x,float y,float w,float h,Color c,float angle=0){
    if(w<=0||h<=0)return;
    if(ns==sprites.Count){
        var obj=Widget<RawImage>("Plate",canvas);obj.raycastTarget=false;sprites.Add(obj);
    }
    var p=sprites[ns++];p.texture=tex;p.color=c;Put(p.rectTransform,x,y,w,h,angle);
 }
 Sprite CardSprite(){
    if(cardSprite)return cardSprite;
    const int S=48;float r=13f;
    var tx=new Texture2D(S,S,TextureFormat.RGBA32,false);tx.filterMode=FilterMode.Bilinear;tx.wrapMode=TextureWrapMode.Clamp;
    for(int y=0;y<S;y++)for(int x=0;x<S;x++){
        float dx=Mathf.Max(0,Mathf.Abs(x-(S-1)*.5f)-(S*.5f-r));
        float dy=Mathf.Max(0,Mathf.Abs(y-(S-1)*.5f)-(S*.5f-r));
        float a=Mathf.Clamp01(r+.5f-Mathf.Sqrt(dx*dx+dy*dy));
        tx.SetPixel(x,y,new Color(1,1,1,a));
    }
    tx.Apply();
    cardSprite=Sprite.Create(tx,new Rect(0,0,S,S),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16));
    return cardSprite;
 }
 void RoundBox(float x,float y,float w,float h,Color c){
    if(nr==rounded.Count){
        var obj=Widget<Image>("Soft card",canvas);obj.raycastTarget=false;rounded.Add(obj);
    }
    var im=rounded[nr++];im.sprite=CardSprite();im.type=Image.Type.Sliced;im.color=c;
    Put(im.rectTransform,x,y,w,h);
 }
 void Card(float x,float y,float w,float h,Color accent,float strength=.94f,float accentWidth=76f){
    RoundBox(x+5,y+8,w,h,new Color(0,0,0,.25f));
    RoundBox(x,y,w,h,Alpha(deep,strength));
    Pic(sheen,x+1,y+1,w-2,h*.68f,new Color(.20f,.46f,.62f,.14f));
    Box(x+22,y,Mathf.Min(w-44,accentWidth),2,accent);
    Box(x,y+3,1,h-6,Alpha(ivory,.08f));
    Box(x+w-1,y+3,1,h-6,Alpha(ivory,.035f));
 }
 void Box(float x,float y,float w,float h,Color c,float angle=0)=>Pic(Texture2D.whiteTexture,x,y,w,h,c,angle);
 void Txt(float x,float y,string text,int size=19,bool center=false,Color? c=null,bool bold=false,float angle=0){
    if(string.IsNullOrEmpty(text))return;
    if(nt==labels.Count){
        var obj=Widget<Text>("Label",canvas);obj.font=font;obj.raycastTarget=false;obj.supportRichText=false;
        obj.horizontalOverflow=HorizontalWrapMode.Overflow;obj.verticalOverflow=VerticalWrapMode.Overflow;labels.Add(obj);
    }
    var t=labels[nt++];t.color=c??ivory;t.text=text;t.fontSize=Mathf.Max(9,Mathf.RoundToInt(size*unit));
    bool latin=true,numeric=true;
    for(int k=0;k<text.Length;k++){
        char ch=text[k];if(ch>127){latin=false;numeric=false;break;}
        if(!(char.IsDigit(ch)||ch==' '||ch=='/'||ch==':'||ch=='.'||ch=='%'||ch=='-'||ch=='−'||ch=='+'||ch=='<'||ch=='>'||ch=='×'||ch=='°'||ch=='∞'))numeric=false;
    }
    t.font=latin&&displayFont&&(size>=16||numeric)?displayFont:font;
    t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
    t.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
    Put(t.rectTransform,center?x-240:x,y,480,size+15,angle);
 }
 #if JET_QA
 Vector2 probe;
 int probePhase;
 void Probe(float x,float y){
    probe=new Vector2(x,y);
    for(probePhase=1;probePhase<=2;probePhase++)DrawDisplay();
    probePhase=0;
 }
 #endif
 bool Click(Rect rect,bool enable=true){
    if(!enable||!rect.Contains(pointer))return false;
    bool down=Input.GetMouseButtonDown(0),up=Input.GetMouseButtonUp(0);
    #if JET_QA
    if(probePhase!=0){down=probePhase==1;up=probePhase==2;}
    #endif
    if(down){pressed=rect;fx.PlayOneShot(tickUI);}
    if(!up||!pressed.Contains(pointer))return false;
    pressed=default;fx.PlayOneShot(confirm);return true;
 }
 bool Btn(float x,float y,float width,string text,bool accent=false,bool enable=true,float height=48){
    var r=new Rect(x,y,width,height);bool over=enable && r.Contains(pointer);
    Color face=over?(accent?Hex("FFDC7B"):Hex("26607A")):!enable?Alpha(blue,.55f):accent?gold:blue;
    RoundBox(x,y,width,height,face);
    if(accent)Box(x+14,y+3,width-28,1,Alpha(ivory,.42f));
    else if(over)Box(x+14,y+3,width-28,1,Alpha(aqua,.42f));
    if(over&&!accent)Box(x+2,y+10,2,height-20,aqua);
    Txt(x+width/2,y+(height-33)*.5f,text,18,true,!enable?mist:accent?deep:ivory,true);
    return Click(r,enable);
 }
 string Field(float x,float y,float width,string value,int max){
    var f=max==9?betField:joinField;
    if(!f.gameObject.activeSelf)f.text=value;
    f.textComponent.fontSize=Mathf.RoundToInt(17*unit);
    RoundBox(x,y,width,46,f.isFocused?Alpha(Hex("16465F"),.97f):Alpha(Hex("0D293D"),.92f));
    Put((RectTransform)f.transform,x,y,width,46);
    Box(x+8,y+44,width-16,2,f.isFocused?aqua:Alpha(blue,.9f));
    return f.text;
 }
 void DrawDisplay(){
    unit=Mathf.Min(Screen.width/1280f,Screen.height/720f)*Mathf.Clamp(uiScale,.8f,1f);
    if(unit<=0)return;
    pointer=new Vector2(640+(Input.mousePosition.x-Screen.width*.5f)/unit,360-(Input.mousePosition.y-Screen.height*.5f)/unit);
    #if JET_QA
    if(probePhase!=0)pointer=probe;
    #endif
    if(uiPage!=page){uiPage=page;arrive=Time.unscaledTime;}
    if(page!=1||!Host)joinField.gameObject.SetActive(false);
    if(page!=1)nickField.gameObject.SetActive(false);
    if(page!=2||panel!=2||spin>0)betField.gameObject.SetActive(false);
    ns=nt=nr=layer=0;
    Interface();
    for(int i=ns;i<sprites.Count;i++)if(sprites[i].gameObject.activeSelf)sprites[i].gameObject.SetActive(false);
    for(int i=nt;i<labels.Count;i++)if(labels[i].gameObject.activeSelf)labels[i].gameObject.SetActive(false);
    for(int i=nr;i<rounded.Count;i++)if(rounded[i].gameObject.activeSelf)rounded[i].gameObject.SetActive(false);
 }
}
