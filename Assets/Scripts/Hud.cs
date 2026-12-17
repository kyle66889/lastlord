using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
// Blue-and-gold interface after the concept sheet: resource pill, wave banner, hero portrait bar,
// build hammer and in-world bubbles for the gate, mine, horse and tower upgrades.
public partial class Frontier {
    const int Ink=0x13264A,Deep=0x061127,Gold=0xF2C14E,Trim=0xC98A2E,White=0xFFF6DB,Dim=0xB7CAE0,Green=0x3CC54A;
    GUIStyle label;
    readonly int[] heroColor={0x2D5C9C,0x8A2F35,0x2F6B3A};
    static readonly Rect[] busts={new Rect(690,34,230,157),new Rect(80,335,220,150),new Rect(395,335,220,150)};
    void RectAt(float x,float y,float w,float h,int color,float alpha=1,float radius=0){
        if(w<=0||h<=0)return;
        Color c=Hue(color);c.a=alpha;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }
    void Panel(float x,float y,float w,float h,int fill=Ink,int border=Trim,float radius=17){
        RectAt(x,y+4,w,h,Deep,.6f,radius);
        RectAt(x,y,w,h,0xFFE08A,1,radius);
        RectAt(x+2,y+2,w-4,h-4,border,1,radius-1);
        RectAt(x+5,y+5,w-10,h-10,fill,1,radius-3);
        RectAt(x+7,y+6,w-14,Max(4,h*.42f),0xFFFFFF,.07f,radius-5);
    }
    void Panel(Rect r,int fill=Ink,int border=Trim,float radius=17)=>Panel(r.x,r.y,r.width,r.height,fill,border,radius);
    void Text(string str,float x,float y,float w,float h,int size,int color=White,TextAnchor align=TextAnchor.MiddleCenter){
        label.fontSize=size;label.alignment=align;
        label.normal.textColor=Hue(Deep);
        GUI.Label(new Rect(x+1,y+2,w,h),str,label);
        label.normal.textColor=Hue(color);
        GUI.Label(new Rect(x,y,w,h),str,label);
    }
    void Bar(float x,float y,float w,float h,float v,int c){
        RectAt(x,y,w,h,Deep,1,h/2);
        RectAt(x+2,y+2,(w-4)*Clamp01(v),h-4,c,1,(h-4)/2);
        RectAt(x+4,y+3,(w-8)*Clamp01(v),(h-4)*.35f,0xFFFFFF,.25f,2);
    }
    void Button(string s,float x,float y,float w,float h,bool hot=false){
        Panel(x,y,w,h,hot?0x1E7A34:0x1D3A66,hot?Gold:0x6C86A8);
        Text(s,x,y,w,h,29,hot?0xFFF6C8:White);
    }
    void Icon(Rect r,Rect uv)=>GUI.DrawTextureWithTexCoords(r,ui,UV(uv,512,256));
    float EnemySize(Siege.Foe e)=>(e.type==3?150:e.type==2?108:e.type==1?78:56)*Lerp(.78f,1.1f,(9-e.p.y)/17);
    void Pill(float x,float y,float w,float h,int fill){
        RectAt(x,y+3,w,h,Deep,.55f,h/2);
        RectAt(x,y,w,h,0xFFE08A,1,h/2);
        RectAt(x+3,y+3,w-6,h-6,fill,1,h/2-3);
        RectAt(x+6,y+5,w-12,h*.35f,0xFFFFFF,.18f,h/4);
    }
    void Home(){
        RectAt(0,0,720,H,0x061127,.42f);
        float y=Max(top+20,H*.12f);
        Panel(70,y,580,300,0x102347,Trim,34);
        Text("最 后 的 领 主",70,y+44,580,100,72,Gold);
        Text("L A S T    L O R D",70,y+142,580,46,28);
        RectAt(200,y+200,320,3,Gold,.7f);
        Text("试玩关卡  ·  英雄等级 "+(rank+1)+"  ·  永久伤害 +"+5*rank+"%",70,y+214,580,48,22,Dim);
        Panel(110,MenuY,500,112,0x1C6E3A,Gold,30);
        Text(Stage,138,MenuY+8,300,60,40,White,TextAnchor.MiddleLeft);
        Text("十波守城  ·  第五波精英  ·  第十波首领",140,MenuY+62,440,38,20,0xD8F5C8,TextAnchor.MiddleLeft);
        Text("出战 ›",440,MenuY,150,112,34,Gold);
        Text("拖动领主采矿   ·   拖动英雄布防   ·   守住城门",0,MenuY+140,720,44,21);
        RectAt(0,bottom-10,720,H-bottom+10,0x0A1A36,.97f);
        RectAt(0,bottom-12,720,5,Trim);RectAt(0,bottom-10,720,2,0xFFE08A);
        Text("单关试玩版  ·  不含任何付费内容",0,bottom+40,720,60,22,Dim);
    }
    void World(){
        float z=zoom;
        foreach(var e in game.enemies)if(e.life<e.max||e.type>=2){
            V p=Pixel(e.p)-V.up*(EnemySize(e)*z+8);
            float w=e.type==3?104:e.type==2?62:42;
            Bar(p.x-w/2,p.y,w,e.type>=2?12:9,e.life/e.max,0xFB3B2D);
            if(e.type>=2)Text(e.type==3?"首领":"精英",p.x-52,p.y-32,104,32,20,Gold);
        }
        for(int i=0;i<3;i++){
            if(i==game.mine)continue;
            // The painted mine has room above it; the crystal piles take their tag underneath.
            V p=i==0?Pixel(game.mines[0],1.9f):Pixel(game.mines[i])+V.up*22;
            p.x=Clamp(p.x,52,668);
            RectAt(p.x-46,p.y-15,92,30,Deep,.72f,15);
            Text("+"+game.rates[i]+" / 秒",p.x-46,p.y-16,92,32,18,0x9BF7FF);
        }
        if(game.mine!=-1){
            int m=Max(0,game.mine);V p=Pixel(game.mines[m],2.3f);p.x=Clamp(p.x,100,620);
            if(game.mine==-2){
                RectAt(p.x-96,p.y-20,192,40,0x5A1212,.88f,20);Text("狼骑兵打断采矿",p.x-96,p.y-20,192,40,20,0xFFC9B8);
            }else{
                int rate=RoundToInt(game.rates[m]*(1+.35f*game.perks[3]));
                Icon(new Rect(p.x-74,p.y-50,52,44),oreUV);
                Text("+"+rate,p.x-18,p.y-52,96,48,34,White,TextAnchor.MiddleLeft);
                Bar(p.x-70,p.y+2,140,16,Repeat(game.ore,10)/10,Green);
            }
        }
        for(int i=0;i<4;i++){
            var t=game.towers[i];V p=Pixel(t.p)+V.up*6;
            RectAt(p.x-42,p.y,84,24,Deep,.78f,12);
            Text(posts[i]+" "+t.level,p.x-42,p.y-1,84,26,16,Gold);
        }
        var gate=GateBar;
        Icon(new Rect(gate.x-142,gate.y-21,40,41),shieldUV);
        Bar(gate.x-104,gate.y-14,236,28,(float)game.gate/game.Hp,game.hurt>0?0xF15939:Green);
        Text(game.gate+" / "+game.Hp,gate.x-104,gate.y-16,236,30,19);
        int at=game.Near();
        if(at>=0){
            var b=Bubble();
            bool door=at==4,max=!door&&game.towers[at].level==5,full=door&&game.gate>=game.Hp;
            int cost=door?40:game.towers[at].Cost;bool can=!max&&!full&&game.ore>=cost;
            Pill(b.x,b.y,b.width,b.height,can?0x2E9B3A:0x4C5A6E);
            if(max||full)Text(max?"已满级":"城门完好",b.x,b.y,b.width,b.height,24);
            else{
                Icon(new Rect(b.x+10,b.y+6,36,42),arrowUV);
                Icon(new Rect(b.x+48,b.y+8,44,38),oreUV);
                Text(cost.ToString(),b.x+92,b.y,62,b.height,28,can?White:0xD0D6E0,TextAnchor.MiddleLeft);
            }
            float tip=at==4?gate.x:Pixel(game.towers[at].p).x;
            RectAt(Clamp(tip,b.x+18,b.xMax-18)-7,b.yMax-2,14,10,can?0x2E9B3A:0x4C5A6E);
        }
        if(!game.mounted){
            V p=HorseTag;
            Panel(p.x-95,p.y-29,190,58,0x16305A,Trim,22);
            Text("骑乘  ·  移速×2",p.x-95,p.y-30,190,58,22);
            RectAt(p.x-7,p.y+26,14,10,Trim);
        }
        if(stick!=-99){
            RectAt(origin.x-78,origin.y-78,156,156,Ink,.45f,78);
            RectAt(origin.x-35+motion.x*67,origin.y-35-motion.y*67,70,70,White,.75f,35);
        }
    }
    void TopBar(){
        Pill(14,top+6,190,58,Ink);
        Icon(new Rect(22,top+13,52,44),oreUV);
        Text(((int)game.ore).ToString(),78,top+6,118,58,32,White,TextAnchor.MiddleLeft);
        Panel(222,top,276,76,0x15305E,Trim,20);
        Text("第 "+Max(1,game.wave)+" 波 / 10",222,top+4,276,46,30,White);
        int total=14+Max(1,game.wave)*3;
        float progress=game.phase==Siege.Phase.Ready?1:1-(game.left+game.enemies.Count)/(float)total;
        Bar(246,top+50,228,14,progress,Green);
        Panel(SpeedButton,0x15305E,Trim,14);
        Text("×"+speed,SpeedButton.x,SpeedButton.y,SpeedButton.width,SpeedButton.height,30);
        Icon(PauseButton,pauseUV);
        if(game.Fusion)Text("冰爆箭雨",14,top+70,190,36,22,0x84FFFF);
        if(game.phase==Siege.Phase.Ready){
            var r=ReadyButton;Pill(r.x,r.y,r.width,r.height,0x1F7A3A);
            Text("迎战第 "+(game.wave+1)+" 波   "+CeilToInt(game.wait)+"s",r.x,r.y,r.width,r.height,25);
        }
        string hint=drag>=0&&moved?"松手部署，拖到塔上即可驻防":notice>0?message:game.clock<24?"拖动英雄布防  ·  轻点头像释放大招":"";
        if(hint!=""){
            float cy=top+(game.phase==Siege.Phase.Ready?160:90);
            RectAt(66,cy,588,48,Deep,.8f,24);Text(hint,66,cy,588,48,22);
        }
    }
    void HeroBar(){
        RectAt(0,bottom-10,720,H-bottom+10,0x0A1A36,.97f);
        RectAt(0,bottom-12,720,5,Trim);RectAt(0,bottom-10,720,2,0xFFE08A);
        for(int i=0;i<3;i++){
            var r=Card(i);var h=game.heroes[i];float cd=h.cooldown;
            bool ready=cd<=0&&game.enemies.Count>0;
            Panel(r,heroColor[i],ready?0xFFE08A:Trim,16);
            var inner=new Rect(r.x+7,r.y+7,r.width-14,r.height-38);
            GUI.DrawTextureWithTexCoords(inner,atlas,UV(busts[i],1254,1254));
            if(cd>0){
                float k=cd/18;
                RectAt(inner.x,inner.y,inner.width,inner.height*k,0x000000,.55f,6);
                Text(CeilToInt(cd)+"s",inner.x,inner.y,inner.width,inner.height,40,White);
            }
            if(h.station>=0){RectAt(r.x+8,r.y+8,56,26,Deep,.8f,10);Text("驻塔",r.x+8,r.y+7,56,28,17,0x9BF7FF);}
            RectAt(r.x+5,r.yMax-32,r.width-10,27,Deep,.75f,10);
            Text(names[i],r.x+12,r.yMax-33,80,29,20,White,TextAnchor.MiddleLeft);
            Text("★ "+(rank+1),r.xMax-72,r.yMax-33,62,29,19,Gold,TextAnchor.MiddleRight);
        }
        float pulse=game.Near()>=0?1+.05f*Sin(Time.unscaledTime*8):1;
        var hm=Hammer;float s=hm.width*pulse;
        if(buildMode||game.Near()>=0)RectAt(hm.center.x-s*.56f,hm.center.y-s*.56f,s*1.12f,s*1.12f,0xFFE08A,.35f,s*.56f);
        Icon(new Rect(hm.center.x-s/2,hm.center.y-s/2,s,s),hammerUV);
        Bar(14,bottom+140,522,12,(float)game.xp/game.goal,0x3FA9FF);
    }
    void Modal(){
        RectAt(0,0,720,H,Deep,.65f);
        if(game.phase==Siege.Phase.Choice){
            Panel(46,Mid-287,628,610);
            Text("选择战技",46,Mid-271,628,81,43,Gold);
            Text("寒冰 + 连射  =  冰爆箭雨",46,Mid-195,628,48,23,Dim);
            for(int i=0;i<3;i++){
                int k=game.options[i];float y=Mid-128+i*135;
                Panel(72,y,576,118,heroColor[i],Gold);
                Text(game.skills[k]+"   Lv."+(game.perks[k]+1),100,y+8,520,53,30,Gold,TextAnchor.MiddleLeft);
                Text(game.desc[k],100,y+60,542,43,23,White,TextAnchor.MiddleLeft);
            }
            return;
        }
        bool pause=mode==ScreenMode.Pause,win=game.phase==Siege.Phase.Won;
        Panel(80,Mid-254,560,pause?600:520);
        Text(pause?"暂停守城":win?"峡谷守住了！":"城门失守",80,Mid-236,560,84,48,Gold);
        Text(Stage+"   ·   第 "+game.wave+" 波   ·   击杀 "+game.kills,80,Mid-150,560,49,25);
        Text(pause?"靠近塔楼或城门，点建造锤升级、维修":win?"英雄等级 "+(rank+1)+"   ·   永久伤害 +"+(5*rank)+"%":"先升级火炮，再让法师驻塔",80,Mid-102,560,48,22,Dim);
        Button(pause?"继续守城":win?"再战一局":"重试本关",127,Mid-24,466,84,true);
        Button(pause?"重新开始":"返回主页",127,Mid+74,466,78);
        if(pause){
            Button("返回主页",127,Mid+166,466,78);
            Text(sound?"音效   开":"音效   关",210,Mid+254,300,68,23,Dim);
        }
    }
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint)return;
        if(label==null)label=new GUIStyle{font=font,wordWrap=false};
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(mode==ScreenMode.Home){Home();return;}
        World();TopBar();HeroBar();
        if(!Active)Modal();
    }
}
