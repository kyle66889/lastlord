using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
// Sparse interface in the manner of Kingshot's tower-defence mode: the battlefield carries the
// information (gold build rings with prices on the ground), the screen keeps only the gold
// counter, the wave and gate status, pause and speed, and one round skill button.
public partial class Frontier {
    const int Ink=0x13264A,Deep=0x061127,Gold=0xF2C14E,Trim=0xC98A2E,White=0xFFF6DB,Dim=0xB7CAE0,Green=0x3CC54A;
    GUIStyle label;
    readonly int[] perkColor={0x2D5C9C,0x8A2F35,0x2F6B3A};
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
    void Text(string str,float x,float y,float w,float h,int size,int color=White,TextAnchor align=TextAnchor.MiddleCenter){
        label.fontSize=size;label.alignment=align;
        label.normal.textColor=Hue(Deep);
        GUI.Label(new Rect(x+1,y+2,w,h),str,label);
        label.normal.textColor=Hue(color);
        GUI.Label(new Rect(x,y,w,h),str,label);
    }
    void Bar(float x,float y,float w,float h,float v,int c){
        RectAt(x,y,w,h,Deep,.85f,h/2);
        RectAt(x+2,y+2,(w-4)*Clamp01(v),h-4,c,1,(h-4)/2);
    }
    void Button(string s,float x,float y,float w,float h,bool hot=false){
        Panel(x,y,w,h,hot?0x1E7A34:0x1D3A66,hot?Gold:0x6C86A8);
        Text(s,x,y,w,h,29,hot?0xFFF6C8:White);
    }
    void Icon(Rect r,Rect uv)=>GUI.DrawTextureWithTexCoords(r,ui,UV(uv,512,256));
    void Coin(Rect r)=>GUI.DrawTexture(r,coinIcon,ScaleMode.ScaleToFit);
    const float InfantryHeight=59;
    static float FieldScale(V p)=>Lerp(.78f,1.1f,(9-p.y)/17);
    float EnemySize(Siege.Foe e)=>(e.type==3?110:e.type==2?81:e.type==1?53:InfantryHeight)*FieldScale(e.p);
    // Translucent dark chip used for every small readout.
    void Chip(float x,float y,float w,float h,float alpha=.55f)=>RectAt(x,y,w,h,Deep,alpha,h/2);
    // The plots themselves are drawn on the ground (Frontier.Plots); here go their prices, the
    // caption over the hero while she builds, and edge pointers to plots off screen.
    void Marker(int i,int near){
        if(!Plot(i,near))return;
        bool gate=i==4,can=game.CanBuy(i);
        int cost=gate?40:game.towers[i].Cost;
        if(near==i){
            if(!gate)return;   // the build menu or the upgrade popup takes over
            V h=Pixel(game.lord,1.3f);
            Chip(h.x-110,h.y-40,220,40,.75f);
            Text("修复城池",h.x-104,h.y-41,140,42,20,can?Gold:0xFFC2B5,TextAnchor.MiddleLeft);
            Coin(new Rect(h.x+32,h.y-35,30,30));
            Text(cost.ToString(),h.x+64,h.y-41,50,42,21,can?White:0xFFC2B5,TextAnchor.MiddleLeft);
            return;
        }
        V c=PlotAt(i),size=PlotSize;
        bool off=c.x<30||c.x>690||c.y<top+110||c.y>bottom-80;
        if(off){
            // Pointer at the screen edge toward a plot the gold can already pay for.
            V e=new V(Clamp(c.x,58,662),Clamp(c.y,top+150,bottom-230));
            string arrow=c.x<30?"◀":c.x>690?"▶":c.y<top+110?"▲":"▼";
            Chip(e.x-56,e.y-22,112,44,.75f);
            Coin(new Rect(e.x-48,e.y-17,34,34));
            Text(cost+" "+arrow,e.x-10,e.y-23,64,46,21,Gold,TextAnchor.MiddleLeft);
            return;
        }
        float iw=size.y*.28f;
        Coin(new Rect(c.x-size.x*.36f,c.y-iw*.5f,iw,iw));
        Text(cost.ToString(),c.x-size.x*.36f+iw+2,c.y-size.y/2,size.x*.6f,size.y,Max(24,RoundToInt(27*zoom)),can?White:0xFFC2B5,TextAnchor.MiddleLeft);
    }
    void World(){
        float z=zoom;
        foreach(var e in game.enemies)if(e.life<e.max||e.type>=2){
            V p=Pixel(e.p)-V.up*(EnemySize(e)*z+8);
            float w=e.type==3?104:e.type==2?62:40;
            Bar(p.x-w/2,p.y,w,e.type>=2?11:8,e.life/e.max,0xFB3B2D);
        }
        // Mine yields only while planning between waves; a raided mine says why it stopped.
        for(int i=0;i<3;i++){
            V p=Pixel(game.mines[i])+V.up*24;
            if(game.raided[i]){
                Chip(p.x-66,p.y-15,132,30,.8f);Text("敌军袭矿",p.x-66,p.y-16,132,32,17,0xFFC9B8);
            }else if(game.phase==Siege.Phase.Ready){
                Chip(p.x-38,p.y-14,76,28);Text("+"+game.rates[i]+"/秒",p.x-38,p.y-15,76,30,17,0x9BF7FF);
            }
        }
        // Level tag under every built tower.
        foreach(var t in game.towers)if(t.level>0){
            V f=Pixel(t.p)+V.up*6;
            Chip(f.x-34,f.y,68,26,.7f);Text("Lv."+t.level,f.x-34,f.y-1,68,28,17,t.level==game.Cap?Gold:White);
        }
        int near=game.Near();
        if(game.Intro&&game.wave<=1&&!Menu&&game.ore>=40&&System.Array.TrueForAll(game.towers,t=>t.level==0)){
            var a=PlotAt(0);
            Text("▼",a.x-40,a.y-98+8*Sin(game.clock*5),80,62,43,Gold);
        }
        for(int i=0;i<=4;i++)Marker(i,near);
        // Castle health over the castle itself.
        V top=CastleTop;
        Icon(new Rect(top.x-104,top.y-16,30,31),shieldUV);
        Bar(top.x-70,top.y-9,170,18,(float)game.gate/game.Hp,game.hurt>0?0xF15939:Green);
        if(Menu)BuildMenu();
        if(UpgradeTarget>=0)UpgradeMenu();
        if(stick!=-99&&stickMoved){
            RectAt(origin.x-70,origin.y-70,140,140,Ink,.32f,70);
            RectAt(origin.x-30+motion.x*60,origin.y-30-motion.y*60,60,60,White,.6f,30);
        }
    }
    // Labels for the standing build choices (Frontier.Choices draws the pedestals and towers):
    // a caption over the arc, and under each pedestal the tower's name, trait and price.
    void BuildMenu(){
        float high=9999;for(int k=0;k<game.Kinds;k++)high=Min(high,ChoiceSpot(k).y-ChoiceHeight-70);
        float a=Clamp01(ChoicePop(0));
        var old=GUI.color;GUI.color=new Color(1,1,1,a);
        Chip(240,high,240,40,.8f);Text(game.Intro?"点击建造箭塔":"选择要建造的塔",240,high-1,240,42,21,Gold);
        for(int k=0;k<game.Kinds;k++){
            float pop=Clamp01(ChoicePop(k));if(pop<=.01f)continue;
            GUI.color=new Color(1,1,1,pop);
            V s=ChoiceSpot(k);bool can=game.ore>=Siege.Price[k];
            float y=s.y+14*zoom;
            Chip(s.x-76,y,152,38,.8f);
            Text(posts[k],s.x-68,y,76,38,20,can?White:Dim,TextAnchor.MiddleLeft);
            Coin(new Rect(s.x+4,y+8,22,22));
            Text(Siege.Price[k].ToString(),s.x+28,y,50,38,20,can?Gold:0xFF9A8A,TextAnchor.MiddleLeft);
        }
        GUI.color=old;
    }
    // Upgrade popup over the tower the hero stands beside: two directions to choose from, each
    // showing how many points it already has.
    void UpgradeMenu(){
        var t=game.towers[UpgradeTarget];var r=UpgradePanel;bool can=game.ore>=t.Cost;
        V foot=Pixel(t.p);float tip=Clamp(foot.x,r.x+40,r.xMax-40);
        Panel(r.x,r.y,r.width,r.height,0x13264A,Gold,20);
        Text("▼",tip-20,r.yMax-14,40,34,26,Gold);
        Text(posts[t.kind]+"  Lv."+t.level+" → "+(t.level+1),r.x+22,r.y+8,280,40,23,White,TextAnchor.MiddleLeft);
        Coin(new Rect(r.xMax-128,r.y+14,30,30));
        Text(t.Cost.ToString(),r.xMax-94,r.y+8,80,40,24,can?Gold:0xFF9A8A,TextAnchor.MiddleLeft);
        for(int j=0;j<(game.Intro?1:2);j++){
            var c=UpgradeCard(j);int points=j==0?t.a:t.b;
            Panel(c.x,c.y,c.width,c.height,can?(j==0?0x1D3A66:0x5A2A3A):0x2A3140,can?0xFFE08A:0x6C7A90,14);
            Text(paths[t.kind*2+j],c.x,c.y+10,c.width,36,25,can?Gold:Dim);
            string dots="";for(int n=0;n<game.Cap-1;n++)dots+=n<points?"●":"○";
            Text(dots,c.x,c.y+48,c.width,28,20,can?0xFFE08A:Dim);
            Text(pathInfo[t.kind*2+j],c.x,c.y+80,c.width,28,16,can?White:Dim);
            Chip(c.x+30,c.yMax-44,c.width-60,32,.6f);
            Text(can?"升级":"金币不足",c.x+30,c.yMax-45,c.width-60,34,19,can?0x9BF79B:0xFF9A8A);
        }
    }
    void TopBar(){
        Chip(PauseButton.x,PauseButton.y,PauseButton.width,PauseButton.height);
        Icon(new Rect(PauseButton.x+10,PauseButton.y+8,44,40),pauseUV);
        Chip(SpeedButton.x,SpeedButton.y,SpeedButton.width,SpeedButton.height);
        Text("×"+speed,SpeedButton.x,SpeedButton.y,SpeedButton.width,SpeedButton.height,26,speed>1?Gold:White);
        // Wave and gate in the middle.
        Chip(250,top,220,60);
        Text("第 "+Max(1,game.wave)+" / "+game.Waves+" 波",250,top-2,220,40,24);
        int total=game.Count(game.wave);
        float progress=game.phase==Siege.Phase.Ready?1:1-(game.left+game.enemies.Count)/(float)total;
        Bar(276,top+40,168,10,progress,Gold);
        var castle=CastleTop;
        if(castle.y<top+100||castle.y>bottom-60||castle.x<0||castle.x>720){
            Icon(new Rect(262,top+68,26,27),shieldUV);
            Bar(294,top+74,150,14,(float)game.gate/game.Hp,game.hurt>0?0xF15939:Green);
        }
        foreach(var enemy in game.enemies)if(enemy.type==3){
            Chip(170,top+105,380,66,.85f);
            Text(game.Intro?"赤甲队长":"敌军首领",170,top+106,380,34,22,Gold);
            Bar(198,top+143,324,16,enemy.life/enemy.max,0xEF4538);
        }
        // Gold, the one big number.
        Chip(540,top,166,60,.6f);
        Text(((int)game.ore).ToString(),550,top,100,60,34,White,TextAnchor.MiddleRight);
        Coin(new Rect(656,top+8,44,44));
        if(game.phase==Siege.Phase.Ready){
            var r=ReadyButton;
            RectAt(r.x,r.y,r.width,r.height,0x1F7A3A,.92f,r.height/2);
            Text("第 "+(game.wave+1)+" 波  "+CeilToInt(game.wait)+"s  ▶",r.x,r.y,r.width,r.height,23);
        }
        if(notice>0){
            float a=Clamp01(notice*3),y=top+(game.phase==Siege.Phase.Ready||game.wave==game.Waves?172:112);
            label.fontSize=21;float w=Min(680,label.CalcSize(new GUIContent(message)).x+48);
            RectAt(360-w/2,y,w,44,Deep,.72f*a,22);
            var old=GUI.color;GUI.color=new Color(1,1,1,a);Text(message,360-w/2,y,w,44,21);GUI.color=old;
        }
    }
    void SkillBar(){
        V c=SkillButton;float r=SkillRadius;float cd=game.skill;bool ready=cd<=0;
        RectAt(c.x-r-6,c.y-r-2,2*r+12,2*r+12,Deep,.5f,r+6);
        RectAt(c.x-r-5,c.y-r-5,2*r+10,2*r+10,ready?0xFFE08A:Trim,1,r+5);
        GUI.DrawTextureWithTexCoords(new Rect(c.x-r,c.y-r,2*r,2*r),ui,UV(archerUV,512,256));
        if(!ready){
            RectAt(c.x-r,c.y-r,2*r,2*r,0x000000,.55f,r);
            Text(CeilToInt(cd).ToString(),c.x-r,c.y-r,2*r,2*r,40);
            // Cooldown dots around the rim.
            float k=1-cd/Siege.SkillTime;
            for(int i=0;i<24;i++){
                float a=PI/2-i*2*PI/24;V d=c+new V(Cos(a),-Sin(a))*(r+12);
                RectAt(d.x-3,d.y-3,6,6,i<k*24?Gold:Deep,i<k*24?1:.6f,3);
            }
        }else{
            float glow=.25f+.2f*Sin(Time.unscaledTime*4);
            RectAt(c.x-r-12,c.y-r-12,2*r+24,2*r+24,Gold,glow*.5f,r+12);
            GUI.DrawTextureWithTexCoords(new Rect(c.x-r,c.y-r,2*r,2*r),ui,UV(archerUV,512,256));
        }
        Chip(c.x-42,c.y+r-6,84,30,.8f);
        Text("齐射",c.x-42,c.y+r-7,84,32,19,ready?Gold:Dim);
        // Battle experience toward the next perk choice, a thin bar along the bottom.
        Bar(20,bottom-30,c.x-r-50,10,(float)game.xp/game.goal,0x3FA9FF);
    }
    void Modal(){
        RectAt(0,0,720,H,Deep,.65f);
        if(game.phase==Siege.Phase.Choice){
            Panel(46,Mid-287,628,610);
            Text("选择战技",46,Mid-271,628,81,43,Gold);
            Text(game.Intro?"选择一项，本关持续生效":"寒冰 + 连射  =  冰爆箭雨",46,Mid-195,628,48,23,Dim);
            for(int i=0;i<3;i++){
                int k=game.options[i];float y=Mid-128+i*135;
                Panel(72,y,576,118,perkColor[i],Gold);
                Text(game.skills[k]+"   Lv."+(game.perks[k]+1),100,y+8,520,53,30,Gold,TextAnchor.MiddleLeft);
                Text(game.desc[k],100,y+60,542,43,23,White,TextAnchor.MiddleLeft);
            }
            return;
        }
        bool pause=mode==ScreenMode.Pause,win=game.phase==Siege.Phase.Won;
        if(win){RewardGUI();return;}
        Panel(80,Mid-254,560,pause?600:520);
        Text(pause?"暂停守城":"城门失守",80,Mid-236,560,84,46,Gold);
        Text("第 "+(stage+1)+" 关  ·  第 "+game.wave+" 波  ·  击杀 "+game.kills,80,Mid-150,560,49,25);
        Text(pause?"移动到塔位建造，靠近防御塔升级":"开局先建箭塔，再去远处的金矿",80,Mid-102,560,48,22,Dim);
        Button(pause?"继续守城":"重试本关  -1",127,Mid-24,466,84,true);
        Button(pause?"重新开始  -1":"返回地图",127,Mid+74,466,78);
        if(pause){
            Button("返回地图",127,Mid+166,466,78);
            Text(sound?"音效   开":"音效   关",210,Mid+254,300,68,23,Dim);
        }
    }
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint)return;
        if(label==null)label=new GUIStyle{font=font,wordWrap=false};
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(Meta){MetaGUI();return;}
        World();TopBar();SkillBar();
        if(!Active)Modal();
    }
}
