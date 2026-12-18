using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
// Out-of-battle screens: the login title, lord creation and the world map. The world map is a tall
// strip of country explored from the bottom up: only the stages already won and the next one can
// be seen, everything beyond lies under cloud, and the cloud rolls back as each stage is won.
// Campaign.cs holds the stages and the save; this file only draws them and reads taps.
public partial class Frontier {
    Profile profile;
    int stage,chosen=-1;
    // Map scroll: map y at the top of the screen, and where it is easing to. fogAt is the cloud
    // line in stage units; it lags the save, so a newly won stage rolls the cloud back on screen.
    float mapY,mapGoal,fogAt,resetArm;
    // Lord creation in progress.
    string draft="";int crestPick;TouchScreenKeyboard keyboard;
    // Touch on the meta screens: a drag scrolls the map, a short press is a tap.
    int metaFinger=-99;V metaStart;float metaScroll;bool metaDrag;
    bool Meta=>mode==ScreenMode.Login||mode==ScreenMode.Create||mode==ScreenMode.Map;

    // ---- World map scenery, built once ----------------------------------------------------
    Texture2D grass;Material lawn;Mesh field,pine,bush;
    readonly List<V> trail=new List<V>();
    struct Tree{public V at;public float size,turn;public bool bush;}
    readonly List<Tree> trees=new List<Tree>();
    // Lakes: centre and size on the map.
    static readonly Vector4[] lakes={new Vector4(610,1960,190,90),new Vector4(110,1180,150,80),new Vector4(620,820,170,85),new Vector4(120,420,160,80)};
    const float Tile=256;
    void BuildWorld(){
        // Soft sage grass that tiles: a few periodic waves of tone and sparse flowers, no fine noise.
        grass=new Texture2D(256,256,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
        var px=new Color32[256*256];var rng=new System.Random(3);
        for(int y=0;y<256;y++)for(int x=0;x<256;x++){
            float u=x/256f*2*PI,v=y/256f*2*PI;
            float n=.5f*Sin(u+2*Sin(v))+.3f*Sin(2*v+u+1.3f)+.2f*Sin(3*u-v+.7f);
            var c=Color.Lerp(new Color(.36f,.64f,.3f),new Color(.45f,.73f,.36f),.5f+.35f*n);
            px[y*256+x]=c;
        }
        for(int i=0;i<70;i++){
            int x=rng.Next(256),y=rng.Next(256);bool flower=i%5==0;
            var c=flower?new Color32(250,226,120,255):new Color32(110,178,84,255);
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)if(!flower||Abs(dx)+Abs(dy)<2)
                px[((y+dy)&255)*256+((x+dx)&255)]=c;
        }
        grass.SetPixels32(px);grass.Apply();
        lawn=Sheet(grass);field=Instantiate(quad);
        // Low-poly pine and bush, lit like the rest of the 3D props.
        var k=new Kit();
        k.Prism(Vector3.zero,.07f,.3f,6,0x7A4A2A);
        k.Cone(new Vector3(0,.2f,0),.42f,.55f,7,0x2F7D3B);
        k.Cone(new Vector3(0,.5f,0),.34f,.5f,7,0x3A9145);
        k.Cone(new Vector3(0,.8f,0),.25f,.45f,7,0x4CA552);
        pine=k.Bake();
        k=new Kit();
        k.Cone(Vector3.zero,.34f,.32f,7,0x3E8E3A);k.Cone(new Vector3(.16f,0,.08f),.24f,.26f,6,0x4DA046);
        bush=k.Bake();
        // The road: a Catmull-Rom curve from the bottom edge through every stage, resampled evenly.
        var nodes=new List<V>{new V(360,Campaign.Height+80)};
        foreach(var s in Campaign.Stages)nodes.Add(s.spot);
        nodes.Add(nodes[nodes.Count-1]+new V(60,-260));
        trail.Clear();V last=nodes[0];trail.Add(last);
        for(int i=0;i<nodes.Count-1;i++){
            V p0=nodes[Max(0,i-1)],p1=nodes[i],p2=nodes[i+1],p3=nodes[Min(nodes.Count-1,i+2)];
            for(int j=1;j<=60;j++){
                float t=j/60f;
                V q=.5f*(2*p1+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t);
                if(V.Distance(q,last)>=15){trail.Add(q);last=q;}
            }
        }
        // Clumps of trees, kept off the road, the stage sites and the lakes.
        trees.Clear();
        for(int c=0;c<70;c++){
            var centre=new V(30+(float)rng.NextDouble()*660,-200+(float)rng.NextDouble()*(Campaign.Height+300));
            int count=3+rng.Next(5);
            for(int j=0;j<count;j++){
                var at=centre+new V((float)rng.NextDouble()*140-70,(float)rng.NextDouble()*100-50);
                if(Clear(at))trees.Add(new Tree{at=at,size=.8f+(float)rng.NextDouble()*.55f,turn=(float)rng.NextDouble()*360,bush=rng.Next(4)==0});
            }
        }
    }
    bool Clear(V at){
        foreach(var q in trail)if(V.Distance(q,at)<62)return false;
        foreach(var s in Campaign.Stages)if(V.Distance(s.spot,at)<125)return false;
        foreach(var l in lakes)if(Pow((at.x-l.x)/(l.z*.6f),2)+Pow((at.y-l.y)/(l.w*.7f),2)<1)return false;
        return true;
    }
    // Ground point under a screen position (the inverse of the camera tilt used by Floor).
    Vector3 GroundAt(V q)=>new Vector3((q.x-360)/60,0,(H/2-q.y)*.023570226f);
    V OnMap(V spot)=>spot-new V(0,mapY);
    // The cloud line: a little above the frontier stage.
    float FogLine(float at){
        int a=Min(FloorToInt(at),Campaign.Stages.Length-1),b=Min(a+1,Campaign.Stages.Length-1);
        return Lerp(Campaign.Stages[a].spot.y,Campaign.Stages[b].spot.y,at-a)-190;
    }
    float ClampMap(float y){
        float low=FogLine(fogAt)-H*.32f,high=Campaign.Height-H+40;
        return Clamp(y,Min(low,high),high);
    }
    float Focus(int i)=>ClampMap(Campaign.Stages[i].spot.y-H*.58f);

    void WorldScene(float dt){
        float t=Time.unscaledTime;
        fogAt=MoveTowards(fogAt,profile.Frontier,dt*.6f);
        if(metaFinger==-99||!metaDrag)mapY=Lerp(mapY,mapGoal,1-Exp(-dt*5));
        // Grass: one screen-sized card whose texture scrolls with the map.
        float upper=-mapY/Tile,lower=-(mapY+H)/Tile;
        field.uv=new[]{new V(0,lower),new V(720/Tile,lower),new V(0,upper),new V(720/Tile,upper)};
        Sprite(field,lawn,new V(360,H/2),720,H,30);
        // Ground decals sit at fixed depths just in front of the grass, so they never cut each other.
        foreach(var l in lakes){
            V c=OnMap(new V(l.x,l.y));if(c.y<-l.w||c.y>H+l.w)continue;
            tint.SetColor("_Tint",new Color(.25f,.42f,.3f,.9f));Sprite(quad,shade,c+new V(4,6),l.z*1.12f,l.w*1.18f,29.7f,0,tint);
            tint.SetColor("_Tint",new Color(.27f,.6f,.84f,1));Sprite(quad,shade,c,l.z,l.w,29.65f,0,tint);
            tint.SetColor("_Tint",new Color(.62f,.86f,1f,.55f));Sprite(quad,shade,c-new V(l.z*.15f,l.w*.12f),l.z*.5f,l.w*.36f,29.6f,0,tint);
        }
        foreach(var q in trail){
            V c=OnMap(q);if(c.y<-40||c.y>H+40)continue;
            tint.SetColor("_Tint",new Color(.42f,.36f,.24f,.32f));Sprite(quad,shade,c+new V(3,4),82,52,29.5f,0,tint);
        }
        foreach(var q in trail){
            V c=OnMap(q);if(c.y<-40||c.y>H+40)continue;
            tint.SetColor("_Tint",new Color(.9f,.73f,.6f,1));Sprite(quad,shade,c,66,42,29.45f,0,tint);
        }
        foreach(var tr in trees){
            V c=OnMap(tr.at);if(c.y<-120||c.y>H+40)continue;
            tint.SetColor("_Tint",new Color(.08f,.12f,.05f,.35f));
            Sprite(quad,shade,c+new V(12*tr.size,4),58*tr.size,22*tr.size,29.3f,0,tint);
            var pose=Matrix4x4.TRS(GroundAt(c),Quaternion.Euler(0,tr.turn,0),Vector3.one*tr.size*(tr.bush?.9f:1.05f));
            Graphics.DrawMesh(tr.bush?bush:pine,pose,solid,0,cam);
        }
        // Stage sites up to the frontier: a landmark on a sandy clearing, the lord at the chosen one.
        int front=profile.Frontier;
        for(int i=0;i<=front;i++){
            var s=Campaign.Stages[i];V c=OnMap(s.spot);if(c.y<-200||c.y>H+120)continue;
            tint.SetColor("_Tint",new Color(.9f,.73f,.6f,1));Sprite(quad,shade,c,170,92,29.44f,0,tint);
            Rect cell=cells[s.landmark];float h=i==Campaign.Stages.Length-1?150:118,w=h*cell.width/cell.height;
            tint.SetColor("_Tint",new Color(.1f,.07f,.04f,.45f));Sprite(quad,shade,c+new V(w*.08f,-h*.06f),w*1.05f,h*.28f,29.2f,0,tint);
            Sprite(tiles[s.landmark],ink,c-V.up*(h*.47f),w,h,Depth(c.y));
            if(i==front&&profile.stars[i]==0)LightAt(c-V.up*h*.5f,(150+30*Sin(t*3))*1f,0xFFE27A,.8f);
        }
        int at=chosen>=0?chosen:front;
        V lordSpot=OnMap(Campaign.Stages[at].spot)+new V(70,14);

        tint.SetColor("_Tint",Hue(Profile.Crests[profile.crest]));
        Sprite(quad,ring,lordSpot,66,24,Depth(lordSpot.y)+.05f,0,tint);
        DrawHuntress(Face(lordSpot,Depth(lordSpot.y)-1),.93f,148,0,0,0,0,t,0,0);
        // Cloud over the unexplored country: a solid sheet beyond the line and a band of puffs on it.
        float line=FogLine(fogAt)-mapY;
        if(line>-120){
            float sheet=Max(0,line-70);
            if(sheet>0){
                tint.SetColor("_Tint",new Color(.93f,.95f,.98f,1));
                Sprite(quad,plain,new V(360,sheet/2),760,sheet+2,-20,0,tint);
            }
            float drift=t*9%60;
            for(int row=0;row<2;row++)for(int j=-1;j<14;j++){
                float x=j*60+drift*(row==0?1:-.7f)+row*30,y=line-(row==0?20:70)+16*Sin(j*1.7f+row);
                tint.SetColor("_Tint",new Color(.74f,.8f,.9f,.85f));
                Sprite(quad,shade,new V(x+6,y+22),190,120,-20.4f+row*.2f,0,tint);
                tint.SetColor("_Tint",new Color(.97f,.98f,1f,1));
                Sprite(quad,shade,new V(x,y),180,112,-20.5f+row*.2f,0,tint);
            }
        }
    }

    // ---- Screens -------------------------------------------------------------------------------
    void GoMap(){
        mode=ScreenMode.Map;chosen=-1;ResetTouch();metaFinger=-99;chestMap=false;reward=null;
        mapGoal=Focus(profile.Frontier);
    }
    void StartLevel(int i){
        int day=Profile.Today;
        if(!profile.Enter(i,day)){
            GoMap();chosen=profile.Open(i)?i:-1;
            Say(day>profile.checkDay?"请先签到领取 10 次挑战":"今日次数已用完，明天再来");
            return;
        }
        profile.Save();reward=null;chestMap=false;
        stage=i;StartMap(i);
    }
    static readonly string[] surnames={"林","赵","陈","萧","沈","顾","苏","陆","秦","温","韩","叶"};
    static readonly string[] given={"云飞","长风","子墨","天佑","青岚","铁衣","承志","明远","惊鸿","星河","北辰","守义"};
    static string RandomName()=>surnames[Random.Range(0,surnames.Length)]+given[Random.Range(0,given.Length)];
    static string Tidy(string s){
        s=(s??"").Replace("\n","").Replace("\r","").Trim();
        return s.Length>8?s.Substring(0,8):s;
    }
    // Called from Update every frame on the meta screens.
    void MetaUpdate(float dt){
        resetArm-=dt;
        if(keyboard!=null){
            draft=Tidy(keyboard.text);
            if(keyboard.status!=TouchScreenKeyboard.Status.Visible)keyboard=null;
        }
        WorldScene(dt);
    }
    void MetaBack(){
        if(chestMap){chestMap=false;reward=null;return;}
        if(armoryOpen){armoryOpen=false;return;}
        if(mode==ScreenMode.Login)Application.Quit();
        else if(mode==ScreenMode.Create)mode=ScreenMode.Login;
        else if(chosen>=0)chosen=-1;
        else mode=ScreenMode.Login;
    }

    // Shared layout, used for drawing and for taps.
    float LoginY=>Max(top+40,H*.12f);
    Rect LoginButton=>new Rect(127,H*.6f,466,96);
    Rect NewLordLink=>new Rect(200,H*.6f+118,320,60);
    Rect SoundLink=>new Rect(260,bottom-150,200,56);
    float CreateY=>Max(top+20,Mid-420);
    Rect CreateBack=>new Rect(56,CreateY+14,120,56);
    Rect NameField=>new Rect(100,CreateY+360,390,80);
    Rect NameDice=>new Rect(504,CreateY+360,116,80);
    V Swatch(int k)=>new V(360+(k-1.5f)*124,CreateY+548);
    Rect CreateButton=>new Rect(127,CreateY+660,466,92);
    Rect StagePanel=>new Rect(24,bottom-340,672,310);
    Rect DailyButton=>new Rect(430,top+86,276,68);
    Rect ChestsButton=>new Rect(StagePanel.x+26,StagePanel.y+210,330,78);
    Rect FightButton{get{var r=StagePanel;return new Rect(r.xMax-236,r.yMax-116,212,92);}}
    Rect ProfileChip=>new Rect(14,top,330,80);

    void MetaTouch(int id,V p,bool down,bool up){
        if(down&&metaFinger==-99){metaFinger=id;metaStart=p;metaScroll=mapGoal;metaDrag=false;}
        if(id!=metaFinger)return;
        if((p-metaStart).magnitude>14)metaDrag=true;
        if(metaDrag&&!armoryOpen&&!chestMap&&mode==ScreenMode.Map){mapGoal=ClampMap(metaScroll-(p.y-metaStart.y));mapY=mapGoal;}
        if(!up)return;
        metaFinger=-99;
        if(!metaDrag)MetaTap(p);
    }
    void MetaTap(V p){
        if(mode==ScreenMode.Login){
            if(LoginButton.Contains(p)){
                Play(0);
                if(profile.Exists)GoMap();else{mode=ScreenMode.Create;draft=RandomName();crestPick=0;}
            }else if(profile.Exists&&NewLordLink.Contains(p)){
                if(resetArm>0){profile.Reset();fogAt=0;mode=ScreenMode.Create;draft=RandomName();crestPick=0;Play(3);}
                else{resetArm=3;Play(0);}
            }else if(SoundLink.Contains(p)){sound=!sound;PlayerPrefs.SetInt("sound",sound?1:0);PlayerPrefs.Save();Play(0);}
            return;
        }
        if(mode==ScreenMode.Create){
            if(CreateBack.Contains(p)){keyboard=null;mode=ScreenMode.Login;return;}
            if(NameField.Contains(p)){
                if(TouchScreenKeyboard.isSupported)keyboard=TouchScreenKeyboard.Open(draft,TouchScreenKeyboardType.Default,false,false,false,false,"领主名字",8);
                else draft=RandomName();
                return;
            }
            if(NameDice.Contains(p)){draft=RandomName();Play(0);return;}
            for(int k=0;k<Profile.Crests.Length;k++)if(V.Distance(p,Swatch(k))<52){crestPick=k;Play(0);return;}
            if(CreateButton.Contains(p)&&Tidy(draft).Length>0){
                profile.name=Tidy(draft);profile.crest=crestPick;profile.Save();keyboard=null;
                fogAt=profile.Frontier;GoMap();chosen=0;Play(2);Say("欢迎，"+profile.name+"领主。每天签到领取挑战次数",4);
            }
            return;
        }
        if(armoryOpen){ArmoryTap(p);return;}
        if(chestMap){RewardTap(p);return;}
        if(DailyButton.Contains(p)){
            if(profile.CheckIn(Profile.Today)){profile.Save();Play(2);Say("签到成功，今日可挑战 10 次");}
            else Say("今日已签到，剩余 "+profile.Tickets(Profile.Today)+" 次");
            return;
        }
        if(BagButton.Contains(p)){OpenBag();return;}
        // World map.
        if(chosen>=0&&ChestsButton.Contains(p)){
            chestMap=true;reward=null;Play(0);return;
        }
        if(chosen>=0&&FightButton.Contains(p)){Play(0);StartLevel(chosen);return;}
        if(chosen>=0&&StagePanel.Contains(p))return;
        if(ProfileChip.Contains(p)){mode=ScreenMode.Login;Play(0);return;}
        for(int i=0;i<=profile.Frontier;i++){
            V c=OnMap(Campaign.Stages[i].spot);
            if(V.Distance(p,c-new V(0,40))<85){chosen=i;mapGoal=Focus(i);Play(0);return;}
        }
        chosen=-1;
    }

    // ---- GUI -----------------------------------------------------------------------------------
    void MetaGUI(){
        if(armoryOpen){ArmoryGUI();return;}
        if(chestMap){RectAt(0,0,720,H,Deep,.75f);RewardGUI();return;}
        if(mode==ScreenMode.Map)MapGUI();
        else if(mode==ScreenMode.Login)LoginGUI();
        else CreateGUI();
        if(notice>0){
            float a=Clamp01(notice*3),y=top+164;
            label.fontSize=21;float w=Min(680,label.CalcSize(new GUIContent(message)).x+48);
            RectAt(360-w/2,y,w,44,Deep,.72f*a,22);
            var old=GUI.color;GUI.color=new Color(1,1,1,a);Text(message,360-w/2,y,w,44,21);GUI.color=old;
        }
    }
    void Portrait(float cx,float cy,float size,int ring){
        RectAt(cx-size/2-5,cy-size/2-5,size+10,size+10,ring,1,size/2+5);
        RectAt(cx-size/2,cy-size/2,size,size,Deep,1,size/2);
        GUI.DrawTextureWithTexCoords(new Rect(cx-size/2,cy-size/2,size,size),ui,UV(archerUV,512,256));
    }
    void LoginGUI(){
        RectAt(0,0,720,H,Deep,.5f);
        float y=LoginY;
        Panel(70,y,580,300,0x102347,Trim,34);
        Text("最 后 的 领 主",70,y+44,580,100,72,Gold);
        Text("L A S T    L O R D",70,y+142,580,46,28);
        RectAt(200,y+200,320,3,Gold,.7f);
        Text(profile.Exists?"欢迎回来，"+profile.name+"领主":"守住王国最后的城池",70,y+214,580,48,22,Dim);
        var b=LoginButton;
        Button(profile.Exists?"进入领地":"开始游戏",b.x,b.y,b.width,b.height,true);
        if(profile.Exists){
            var r=NewLordLink;
            Text(resetArm>0?"再点一次：清除存档并新建":"新建角色",r.x,r.y,r.width,r.height,21,resetArm>0?0xFF9A8A:Dim);
        }
        var s=SoundLink;Text(sound?"音效   开":"音效   关",s.x,s.y,s.width,s.height,20,Dim);
        Text("单机试玩版  ·  存档保存在本机",0,bottom-80,720,50,19,Dim);
    }
    void CreateGUI(){
        RectAt(0,0,720,H,Deep,.6f);
        float y=CreateY;int crest=Profile.Crests[crestPick];
        Panel(40,y,640,790,0x102347,Trim,30);
        var back=CreateBack;Text("‹ 返回",back.x,back.y,back.width,back.height,21,Dim,TextAnchor.MiddleLeft);
        Text("创建领主",40,y+20,640,70,40,Gold);
        Portrait(360,y+200,190,crest);
        Text("领主名字",100,y+316,300,40,20,Dim,TextAnchor.MiddleLeft);
        var f=NameField;
        RectAt(f.x,f.y,f.width,f.height,crest,1,16);RectAt(f.x+3,f.y+3,f.width-6,f.height-6,Deep,1,14);
        bool blank=Tidy(draft).Length==0;
        Text(blank?"点击输入名字":Tidy(draft),f.x+24,f.y,f.width-40,f.height,30,blank?Dim:White,TextAnchor.MiddleLeft);
        var d=NameDice;Panel(d.x,d.y,d.width,d.height,0x1D3A66,0x6C86A8,16);Text("随机",d.x,d.y,d.width,d.height,24);
        Text("家族纹章",100,y+476,300,40,20,Dim,TextAnchor.MiddleLeft);
        for(int k=0;k<Profile.Crests.Length;k++){
            V c=Swatch(k);bool on=k==crestPick;
            if(on)RectAt(c.x-48,c.y-48,96,96,White,1,48);
            RectAt(c.x-42,c.y-42,84,84,Profile.Crests[k],1,42);
            Text(Profile.CrestNames[k],c.x-60,c.y+46,120,34,18,on?White:Dim);
        }
        var b=CreateButton;
        Button("创建并出发",b.x,b.y,b.width,b.height,!blank);
    }
    void MapGUI(){
        float t=Time.unscaledTime;int front=profile.Frontier;
        // Stage badges: number, name and the stars already won.
        for(int i=0;i<=front;i++){
            var s=Campaign.Stages[i];V c=OnMap(s.spot);if(c.y<-80||c.y>H+80)continue;
            bool won=profile.stars[i]>0,sel=i==chosen;
            float r=sel?36:30,by=c.y+30;
            if(!won)RectAt(c.x-r-8,by-r-8,2*r+16,2*r+16,Gold,.25f+.2f*Sin(t*4),r+8);
            RectAt(c.x-r-3,by-r-3,2*r+6,2*r+6,sel?White:Gold,1,r+3);
            RectAt(c.x-r,by-r,2*r,2*r,won?Profile.Crests[profile.crest]:0x1E7A34,1,r);
            Text((i+1).ToString(),c.x-r,by-r,2*r,2*r,sel?32:28,White);
            Chip(c.x-76,by+r+6,152,36,.72f);
            Text(s.name,c.x-76,by+r+5,152,38,20,sel?Gold:White);
            if(won){string row="";for(int n=0;n<3;n++)row+=n<profile.stars[i]?"★":"☆";Text(row,c.x-60,by+r+42,120,30,22,Gold);}
        }
        // A hint over the cloud line.
        float line=FogLine(fogAt)-mapY-150;
        if(line>top+100&&line<H-200&&front<Campaign.Stages.Length-1&&fogAt>=front-.01f)
            Text("迷雾之外 · 尚未探索",0,line,720,44,22,0x5B6B86);
        // Top bar: the lord and the stars.
        var pc=ProfileChip;Chip(pc.x,pc.y,pc.width,pc.height,.6f);
        Portrait(pc.x+40,pc.y+40,62,Profile.Crests[profile.crest]);
        Text(profile.name,pc.x+84,pc.y+6,240,40,26,White,TextAnchor.MiddleLeft);
        Text("英雄 Lv."+profile.hero.level+"  ·  第 "+(front+1)+" 关",pc.x+84,pc.y+42,240,32,18,Dim,TextAnchor.MiddleLeft);
        Chip(530,top,176,60,.6f);
        Text("★ "+profile.TotalStars+" / "+3*Campaign.Stages.Length,530,top,176,60,26,Gold);
        Button("装备",BagButton.x,BagButton.y,144,64);
        int day=Profile.Today;
        var daily=DailyButton;
        Button(day>profile.checkDay?"签到领取 10 次":"今日剩余 "+profile.Tickets(day)+" 次",daily.x,daily.y,daily.width,daily.height,day>profile.checkDay);
        if(chosen<0){
            Chip(200,bottom-100,320,50,.6f);Text("点击关卡查看详情",200,bottom-101,320,52,21);
            return;
        }
        var st=Campaign.Stages[chosen];var p=StagePanel;
        Panel(p.x,p.y,p.width,p.height,Ink,Gold,24);
        Text("第 "+(chosen+1)+" 关",p.x+30,p.y+18,200,36,21,Dim,TextAnchor.MiddleLeft);
        Text(st.name,p.x+30,p.y+50,420,60,40,Gold,TextAnchor.MiddleLeft);
        bool replay=profile.stars[chosen]==3;
        Text(replay?(GearBag.level==50?"英雄已满级，重刷无奖励":"重刷胜利仅获得 "+Campaign.ReplayXp+" 点英雄经验"):st.blurb,p.x+30,p.y+114,612,40,22,White,TextAnchor.MiddleLeft);
        Text(Campaign.Waves[chosen]+" 波守城  ·  "+Campaign.Unlocks[chosen]+"  ·  建筑最高 Lv."+Campaign.Caps[chosen],p.x+30,p.y+156,612,36,18,Dim,TextAnchor.MiddleLeft);
        var box=ChestsButton;int best=profile.stars[chosen];
        Button(StarsText(best)+(profile.Pending(chosen)?"  领宝箱":"  宝箱"),box.x,box.y,box.width,box.height,profile.Pending(chosen));
        var f=FightButton;
        Button(replay?"重刷  -1":"出战  -1",f.x,f.y,f.width,f.height,profile.Tickets(day)>0);
    }
}
