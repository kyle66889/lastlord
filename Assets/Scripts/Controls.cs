using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
public partial class Frontier {
    enum ScreenMode {Home,Play,Pause}
    ScreenMode mode;
    float H,scale,top,bottom,speed=1,notice;
    int drag=-1,stick=-99,finger=-99,rank;
    V pointer,origin,from,motion;
    bool moved,settled,buildMode,stickMoved,sound=true;
    Font font;
    AudioSource speaker;
    AudioClip[] clips=new AudioClip[5];
    string message;
    const string Stage="青松峡谷";
    string[] names={"骑士","法师","射手"},skills={"震地","火雨","齐射"},posts={"箭塔","火炮","冰塔","火焰塔"};
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(!FindAnyObjectByType<Frontier>())new GameObject("Last Lord").AddComponent<Frontier>();
    }
    void Awake(){
        Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;
        LoadArt();Layout();Frame();
        font=Resources.Load<Font>("Noto");
        rank=PlayerPrefs.GetInt("valor");
        sound=PlayerPrefs.GetInt("sound",1)>0;
        speaker=gameObject.AddComponent<AudioSource>();
        for(int i=0;i<5;i++){
            int n=i==4?18500:3400;
            float[] wave=new float[n];
            for(int j=0;j<n;j++){
                float t=(float)j/n;
                float note=i==4?new[]{523,659,784,1047}[Min(3,(int)(t*4))]:new[]{643,282,880,163}[i];
                wave[j]=.16f*(1-t)*Sin(2*PI*note*j/22050f*(i==3?1-.3f*t:1));
            }
            clips[i]=AudioClip.Create("tone",n,1,22050,false);clips[i].SetData(wave,0);
        }
        StartMap();mode=ScreenMode.Home;
    }
    void Play(int i){if(sound)speaker.PlayOneShot(clips[i]);}
    void StartMap(){
        game=new Siege(0,rank,Random.Range(0,1000000));
        game.shot=(a,b,k)=>Effect(a,b,k);
        game.burst=(p,k)=>Effect(p,p,k,true);
        ResetTouch();fx=0;System.Array.Clear(effects,0,effects.Length);
        mode=ScreenMode.Play;settled=false;speed=1;buildMode=false;
        Say("按住空地拖动领主，靠近矿车自动采矿",5);
    }
    void ResetTouch(){drag=-1;finger=stick=-99;motion=V.zero;}
    void Say(string text,float duration=2.4f){message=text;notice=duration;}
    void Layout(){
        scale=Screen.width/720f;H=Screen.height/scale;
        top=(Screen.height-Screen.safeArea.yMax)/scale+12;
        bottom=H-Screen.safeArea.yMin/scale-156;
        Fit(bottom-10);
    }
    bool Finished=>game.phase==Siege.Phase.Won||game.phase==Siege.Phase.Lost;
    bool Active=>mode==ScreenMode.Play&&!Finished&&game.phase!=Siege.Phase.Choice;
    void OnApplicationPause(bool pause){if(pause&&Active){mode=ScreenMode.Pause;ResetTouch();}}
    void Update(){
        Layout();Frame();float dt=Min(Time.unscaledDeltaTime,.08f);
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(mode==ScreenMode.Home)Application.Quit();
            else if(mode==ScreenMode.Pause)mode=ScreenMode.Play;
            else if(Active)mode=ScreenMode.Pause;
            else if(Finished)mode=ScreenMode.Home;
            ResetTouch();
        }
        if(Active&&Input.GetKeyDown(KeyCode.M))Mount(!game.mounted);
        if(Input.touchCount>0){
            for(int i=0;i<Input.touchCount;i++){
                var t=Input.GetTouch(i);
                Handle(t.fingerId,t.position,t.phase==TouchPhase.Began,t.phase==TouchPhase.Ended,t.phase==TouchPhase.Canceled);
            }
        }else if(Input.GetMouseButton(0)||Input.GetMouseButtonUp(0)){
            Handle(-1,Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),false);
        }
        if(Active){
            if(stick==-99)motion=new V((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            int old=game.gate,ore=(int)(game.ore/10),wave=game.wave;
            notice-=dt;
            int ticks=CeilToInt(dt*speed*45);
            for(int i=0;i<ticks;i++)game.Step(dt*speed/ticks,motion);
            if(game.gate<old)Play(3);
            if((int)(game.ore/10)>ore)Play(2);
            if(wave!=game.wave){
                Play(1);Say(game.wave==10?"最后一波  ·  食人魔首领出洞":game.wave==5?"第五波  ·  兽人精英来袭":game.wave==2?"狼骑兵会打断采矿，射手优先射击":"第 "+game.wave+" 波来袭");
            }
            if(!Active){
                ResetTouch();
                if(game.phase==Siege.Phase.Choice)Play(2);
                if(Finished&&!settled){
                    settled=true;bool won=game.phase==Siege.Phase.Won;
                    if(won){rank=Min(10,rank+1);PlayerPrefs.SetInt("valor",rank);PlayerPrefs.Save();}
                    Play(won?4:3);
                }
            }
        }
        Paint(Active?dt*speed:0);
    }
    void Mount(bool on){
        if(game.mounted==on)return;
        game.mounted=on;Play(0);Say(on?"骑乘中  ·  移动速度翻倍，点领主下马":"已下马");
    }
    void Upgrade(){
        if(game.Buy()){Play(2);Say(game.Near()==4?"城门已修复":"工事已加固");}
        else {Play(3);Say(game.Near()==4&&game.gate>=game.Hp?"城门完好":"矿石不足或已满级");}
    }
    float Mid=>H*.5f;
    float MenuY=>Min(bottom-200,H*.62f);
    // Hit areas shared with Hud.cs.
    Rect SpeedButton=>new Rect(560,top+4,66,62);
    Rect PauseButton=>new Rect(636,top+4,72,62);
    Rect ReadyButton=>new Rect(210,top+90,300,60);
    Rect Card(int i)=>new Rect(12+i*172,bottom+2,162,132);
    Rect Hammer=>new Rect(550,bottom-16,158,158);
    V HorseTag=>Pixel(horse,2.15f);
    Rect Bubble(){
        int at=game.Near();if(at<0)return Rect.zero;
        V p=at==4?GateBar-V.up*52:Pixel(game.towers[at].p)-V.up*((TowerHeight(at)+22)*zoom);
        return new Rect(Clamp(p.x-80,8,552),p.y-28,160,54);
    }
    V GateBar=>OnScreen(new V(ArtW/2,1345));
    void Handle(int id,V px,bool down,bool up,bool cancel){
        V p=new V(px.x/scale,H-px.y/scale);
        bool In(float x,float y,float w,float h)=>new Rect(x,y,w,h).Contains(p);
        if(cancel){if(stick==id||finger==id)ResetTouch();return;}
        if(down){
            if(mode==ScreenMode.Home){
                if(In(110,MenuY,500,112)){StartMap();Play(0);}
                return;
            }
            if(mode==ScreenMode.Pause||Finished){
                bool paused=mode==ScreenMode.Pause;
                if(In(127,Mid-24,466,84)){
                    if(paused)mode=ScreenMode.Play;else StartMap();
                    Play(0);
                }else if(In(127,Mid+74,466,78)){
                    if(paused)StartMap();else{StartMap();mode=ScreenMode.Home;}
                    Play(0);
                }else if(paused&&In(127,Mid+166,466,78)){StartMap();mode=ScreenMode.Home;}
                else if(paused&&In(210,Mid+254,300,68)){
                    sound=!sound;PlayerPrefs.SetInt("sound",sound?1:0);PlayerPrefs.Save();Play(0);
                }
                return;
            }
            if(game.phase==Siege.Phase.Choice){
                for(int i=0;i<3;i++)if(In(72,Mid-128+i*135,576,118)){
                    bool fusion=game.Fusion;game.Pick(i);Play(0);
                    if(!fusion&&game.Fusion)Say("融合！冰爆箭雨每 6 秒自动释放");
                }
                return;
            }
            if(PauseButton.Contains(p)){mode=ScreenMode.Pause;ResetTouch();return;}
            if(SpeedButton.Contains(p)){speed=3-speed;Play(0);return;}
            if(V.Distance(p,Hammer.center)<76){
                if(game.Near()>=0)Upgrade();
                else {buildMode=!buildMode;Play(0);Say(buildMode?"走到发光的塔楼或城门旁即可升级":"已收起建造");}
                return;
            }
            if(game.Near()>=0&&Bubble().Contains(p)){Upgrade();return;}
            if(game.phase==Siege.Phase.Ready&&ReadyButton.Contains(p)){game.wait=0;return;}
            if(finger==-99)for(int i=0;i<3;i++){
                if(Card(i).Contains(p)||V.Distance(p,HeroCenter(i))<46*zoom){
                    finger=id;drag=i;pointer=from=p;moved=false;return;
                }
            }
            if(!game.mounted&&(V.Distance(p,Pixel(horse,.8f))<62*zoom||new Rect(HorseTag.x-95,HorseTag.y-30,190,58).Contains(p))){Mount(true);return;}
            if(p.y<bottom-10&&stick==-99){origin=p;stick=id;stickMoved=false;}
        }
        if(id==stick){
            V v=p-origin;
            if(v.magnitude>14)stickMoved=true;
            motion=up?V.zero:V.ClampMagnitude(new V(v.x,-v.y)/72,1);
            if(up){
                stick=-99;
                if(!stickMoved&&game.mounted&&V.Distance(origin,Pixel(game.lord,.9f))<64*zoom)Mount(false);
            }
        }
        if(id==finger&&drag>=0){
            pointer=p;if(V.Distance(from,p)>23)moved=true;
            if(up){
                if(moved&&p.y<bottom-10&&p.y>top+80){
                    game.Place(drag,Ground(p));Play(0);
                    Say(names[drag]+(game.heroes[drag].station<0?"已部署":"已驻塔，强化攻击"));
                }else if(!moved){
                    game.Cast(drag);
                    if(game.heroes[drag].cooldown>=18){Play(1);Say(skills[drag]+"！");}
                    else Say(game.enemies.Count==0?"等待敌军进入战场":"技能冷却中");
                }
                finger=-99;drag=-1;
            }
        }
    }
}
