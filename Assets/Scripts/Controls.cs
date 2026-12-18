using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
// Input and game flow. One archer hero: drag anywhere to walk, she shoots on her own, mines at
// the carts and builds by standing on the gold rings. The camera follows her.
public partial class Frontier {
    enum ScreenMode {Login,Create,Map,Play,Pause}
    ScreenMode mode;
    float H,scale,top,bottom,speed=1,notice,chime;
    readonly System.Collections.Generic.HashSet<int> held=new System.Collections.Generic.HashSet<int>();
    int stick=-99,tip;
    V origin,motion;
    bool settled,stickMoved,sound=true;
    Font font;
    AudioSource speaker;
    AudioClip[] clips=new AudioClip[5];
    string message;
    readonly string[] posts={"箭塔","火炮","冰塔","火焰塔"};
    readonly string[] tips={
        "拖动屏幕移动弓箭手，她会自动射击射程内最近的敌人",
        "金矿会定时弹出金币，靠近就能自动拾取",
        "背着金币走到塔位上，就能选择要建的塔",
        "走到建好的塔旁边，可以选择升级方向",
        "击败敌人会掉落金币，敌人扎堆时点右下角放齐射"
    };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(!FindAnyObjectByType<Frontier>())new GameObject("Last Lord").AddComponent<Frontier>();
    }
    void Awake(){
        Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;
        LoadArt();Layout();Frame();
        font=Resources.Load<Font>("Noto");
        profile=Profile.Load();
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
        StartMap(0);
        fogAt=profile.Frontier;mapY=mapGoal=Focus(profile.Frontier);
        mode=ScreenMode.Login;
    }
    void Play(int i){if(sound)speaker.PlayOneShot(clips[i]);}
    void StartMap(int stage){
        game=new Siege(stage,profile.hero,Random.Range(0,1000000));
        game.shot=(a,b,k)=>Effect(a,b,k);
        game.burst=(p,k)=>Effect(p,p,k,true);
        ResetTouch();yaw=145;stride=pace=lean=aimTurn=0;lastFoot=game.lord;fx=0;System.Array.Clear(effects,0,effects.Length);System.Array.Clear(arrows,0,arrows.Length);
        mode=ScreenMode.Play;settled=false;speed=1;tip=0;notice=0;
        Follow(0,true);
    }
    void ResetTouch(){stick=-99;motion=V.zero;}
    void Say(string text,float duration=2.4f){message=text;notice=duration;}
    void Layout(){
        scale=Screen.width/720f;H=Screen.height/scale;
        top=(Screen.height-Screen.safeArea.yMax)/scale+12;
        bottom=H-Screen.safeArea.yMin/scale;
        Fit();
    }
    bool Finished=>game.phase==Siege.Phase.Won||game.phase==Siege.Phase.Lost;
    bool Active=>mode==ScreenMode.Play&&!Finished&&game.phase!=Siege.Phase.Choice;
    void OnApplicationPause(bool pause){if(pause&&Active){mode=ScreenMode.Pause;ResetTouch();}}
    void Update(){
        Layout();Frame();float dt=Min(Time.unscaledDeltaTime,.08f);notice-=dt;
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(Meta)MetaBack();
            else if(mode==ScreenMode.Pause)mode=ScreenMode.Play;
            else if(Active)mode=ScreenMode.Pause;
            else if(Finished)GoMap();
            ResetTouch();
        }
        if(Input.touchCount>0){
            for(int i=0;i<Input.touchCount;i++){
                var t=Input.GetTouch(i);
                // A quick tap can begin and end inside one slow frame; Unity then only reports
                // the end, so a finger that ends without ever beginning counts as a tap.
                bool began=t.phase==TouchPhase.Began,ended=t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled;
                if(began)held.Add(t.fingerId);
                if(ended&&!held.Remove(t.fingerId)){Handle(t.fingerId,t.position,true,true,false);if(stick==t.fingerId)ResetTouch();continue;}
                Handle(t.fingerId,t.position,began,t.phase==TouchPhase.Ended,t.phase==TouchPhase.Canceled);
            }
        }else if(Input.GetMouseButton(0)||Input.GetMouseButtonUp(0)){
            Handle(-1,Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),false);
        }
        if(Active){
            if(stick==-99)motion=new V((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            if(Input.GetKeyDown(KeyCode.Space))Volley();
            int old=game.gate,ore=(int)(game.ore/10),wave=game.wave;
            int picked=game.picked;
            int ticks=CeilToInt(dt*speed*45);
            for(int i=0;i<ticks;i++)game.Step(dt*speed/ticks,motion);
            chime-=dt;
            if(game.picked>picked&&chime<=0){Play(2);chime=.15f;}
            if(game.gate>old){Play(2);Say("城门已修复");}
            else if(game.gate<old)Play(3);
            if(wave!=game.wave){
                Play(1);Say(game.wave==game.Waves?"最后一波  ·  首领来袭":game.wave==5?"第五波  ·  精英来袭":game.wave==2&&game.Intro?"收集金币，将箭塔升到 2 级":game.wave==2?"快兵会抢占金矿，先射倒它们":"第 "+game.wave+" 波来袭");
            }
            if(notice<=0&&!Menu&&UpgradeTarget<0&&tip<tips.Length&&game.wave<=1)Say((game.Intro?introTips:tips)[tip++],4);
            if(!Active){
                ResetTouch();
                if(game.phase==Siege.Phase.Choice)Play(2);
                if(Finished&&!settled){
                    settled=true;bool won=game.phase==Siege.Phase.Won;
                    if(won){
                        Reward();
                        earned=Campaign.Stars(game.gate,game.Hp);
                        // A first win opens the next stage; the map rolls its cloud back on return.
                        if(profile.Win(stage,earned)&&profile.cleared<Campaign.Stages.Length)
                            Say("新的区域已探明："+Campaign.Stages[profile.cleared].name,5);
                    }
                    Play(won?4:3);
                }
            }
        }
        if(Meta)MetaUpdate(dt);
        else{Follow(dt);Paint(Active?dt*speed:0);}
    }
    int earned;
    void Volley(){
        if(game.skill>0){Say("齐射冷却中");return;}
        if(game.enemies.Count==0){Say("等待敌军进入战场");return;}
        game.Cast();Play(1);Say("齐射！");
    }
    float Mid=>H*.5f;
    // Hit areas shared with Hud.cs.
    Rect PauseButton=>new Rect(14,top,64,60);
    Rect SpeedButton=>new Rect(86,top,64,60);
    Rect ReadyButton=>new Rect(230,top+104,260,54);
    V SkillButton=>new V(636,bottom-104);
    const float SkillRadius=64;
    V CastleTop=>Pixel(game.Gate,3.65f);
    // Build menu: shown while the hero stands on an empty site.
    bool Menu=>Active&&game.Empty(game.Near());
    void Choose(int kind){
        if(game.Build(kind)){Play(2);Say(posts[kind]+"建造完成");}
        else {Play(3);Say("金币不足，先去捡金币");}
    }
    // Upgrade popup: shown above a built tower while the hero stands beside it.
    readonly string[] paths={"连珠箭","穿甲箭","重炮弹","速射炮","霜冻领域","冰锥","烈焰灼烧","爆燃"};
    readonly string[] pathInfo={"每级多射一个敌人","伤害 +35% · 射程更远","伤害 +35% · 爆炸更大","射速 +30%",
        "范围减速 · 冻得更久","伤害 +60% · 射速 +15%","点燃敌人 · 持续掉血","伤害 +25% · 范围更大"};
    int UpgradeTarget{get{
        if(!Active)return -1;int i=game.Near();
        return i>=0&&i<4&&game.towers[i].level>0&&game.towers[i].level<game.Cap?i:-1;
    }}
    // Sits just above the tower's roof, pushed back inside the screen near the edges.
    Rect UpgradePanel{get{
        var t=game.towers[UpgradeTarget];V foot=Pixel(t.p);
        const float w=460,h=240;
        float roof=foot.y-TowerHeight(t)*zoom;
        return new Rect(Clamp(foot.x-w/2,12,708-w),Clamp(roof-h-14,top+120,bottom-h-200),w,h);
    }}
    Rect UpgradeCard(int j){var r=UpgradePanel;return new Rect(r.x+12+j*222,r.y+56,game.Intro?436:214,170);}
    void Improve(int path){
        var t=game.towers[game.Near()];
        if(game.Upgrade(path)){Play(2);Say(posts[t.kind]+"升到 "+t.level+" 级  ·  "+paths[t.kind*2+path]);}
        else {Play(3);Say("金币不足，先去捡金币");}
    }
    void Handle(int id,V px,bool down,bool up,bool cancel){
        V p=new V(px.x/scale,H-px.y/scale);
        bool In(float x,float y,float w,float h)=>new Rect(x,y,w,h).Contains(p);
        if(cancel){if(stick==id)ResetTouch();if(metaFinger==id)metaFinger=-99;return;}
        if(Meta){MetaTouch(id,p,down,up);return;}
        if(down){
            if(mode==ScreenMode.Pause||Finished){
                bool paused=mode==ScreenMode.Pause,won=game.phase==Siege.Phase.Won;
                if(won){RewardTap(p);return;}
                if(In(127,Mid-24,466,84)){
                    if(paused)mode=ScreenMode.Play;else StartLevel(stage);
                    Play(0);
                }else if(In(127,Mid+74,466,78)){
                    if(paused)StartLevel(stage);else GoMap();
                    Play(0);
                }else if(paused&&In(127,Mid+166,466,78)){GoMap();Play(0);}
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
            if(V.Distance(p,SkillButton)<SkillRadius+8){Volley();return;}
            if(Menu)for(int k=0;k<game.Kinds;k++)if(ChoicePop(k)>.5f&&ChoiceRect(k).Contains(p)){Choose(k);return;}
            if(UpgradeTarget>=0){
                for(int j=0;j<(game.Intro?1:2);j++)if(UpgradeCard(j).Contains(p)){Improve(j);return;}
                if(UpgradePanel.Contains(p))return;
            }
            if(game.phase==Siege.Phase.Ready&&ReadyButton.Contains(p)){game.wait=0;return;}
            if(stick==-99){origin=p;stick=id;stickMoved=false;}
        }
        if(id==stick){
            V v=p-origin;
            if(v.magnitude>14)stickMoved=true;
            motion=up?V.zero:V.ClampMagnitude(new V(v.x,-v.y)/72,1);
            if(up)stick=-99;
        }
    }
}
