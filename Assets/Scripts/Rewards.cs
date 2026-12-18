using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class Frontier {
    readonly string[] introTips={
        "走向左侧箭头下的塔位，点击箭塔建造","拖动移动，弓箭手会自动射击",
        "去金矿拾取金币，再回到塔旁升级","升到 2 级，箭塔能同时射击两个目标","敌人聚在一起时，点击右下角释放齐射"
    };
    Gear reward,selected,confirm;
    int gained,materials,previous,page;
    float reveal;
    bool armoryOpen,firstWin;
    Armory GearBag=>profile.hero;
    Rect BagButton=>new Rect(366,top,144,64);
    void Reward(){
        previous=GearBag.level;firstWin=profile.stars[stage]==0;
        gained=(firstWin?100:40)+stage*20;materials=(firstWin?20:5)+stage*2;
        reward=Gear.Roll(stage,firstWin,new System.Random(Random.Range(0,int.MaxValue)));
        GearBag.Grant(gained,materials,reward);
        reveal=Time.unscaledTime;
        // Profile.Win saves the drop, XP and stars in the same record update.
    }
    void RewardGUI(){
        float y=Mid-355;
        Panel(52,y,616,710);
        Text(new string('★',earned)+new string('☆',3-earned),60,y+14,600,56,42,Gold);
        Text(Campaign.Stages[stage].name+"  ·  守城胜利",60,y+72,600,54,36);
        Text("英雄 Lv."+previous+" → Lv."+GearBag.level+"     击杀 "+game.kills,60,y+133,600,44,26,Gold);
        Text("经验 +"+gained+"     强化石 +"+materials,60,y+180,600,36,23);
        float t=Clamp01((Time.unscaledTime-reveal)*2);
        float w=540*SmoothStep(.14f,1,t);
        Panel(360-w/2,y+234,w,145,0x112440,reward.Color);
        if(t>.7f){
            Text("首领宝箱  ·  "+reward.Name,70,y+251,580,52,30,reward.Color);
            Text(reward.Stats,70,y+308,580,48,18);
        }
        Button(reward.worn?"已装备":"立即装备",150,y+402,420,78,!reward.worn);
        string next=firstWin&&stage+1<Campaign.Stages.Length?"已解锁  "+Campaign.Stages[stage+1].name+"  ·  "+Campaign.Unlocks[stage+1]:"战利品已放入装备背包";
        Text(next,60,y+495,600,52,22,Gold);
        Button("再战一局",91,y+576,252,88);
        Button("返回地图",377,y+576,252,88,true);
    }
    void RewardTap(V p){
        float y=Mid-355;
        if(new Rect(150,y+402,420,78).Contains(p)&&!reward.worn){
            GearBag.Equip(reward);profile.Save();Play(2);
        }else if(new Rect(91,y+576,252,88).Contains(p))StartLevel(stage);
        else if(new Rect(377,y+576,252,88).Contains(p))GoMap();
    }
    void OpenBag(){
        armoryOpen=true;page=0;confirm=null;
        selected=GearBag.bag.Count>0?GearBag.bag[GearBag.bag.Count-1]:null;
        Play(0);
    }
    float BagY=>Mid-476;
    Rect ItemRect(int i)=>new Rect(59+i%2*308,BagY+404+i/2*77,294,68);
    Gear Item(int i){
        int j=GearBag.bag.Count-1-page*6-i;
        return j>=0?GearBag.bag[j]:null;
    }
    void ArmoryGUI(){
        float y=BagY;var a=GearBag.Attributes();
        RectAt(0,0,720,H,Deep,.74f);Panel(30,y,660,952);
        Portrait(101,y+69,86,Gold);
        Text("弓箭手  Lv."+GearBag.level,157,y+22,300,49,31,Gold,TextAnchor.MiddleLeft);
        Text(GearBag.level==50?"满级":"经验 "+GearBag.xp+" / "+GearBag.Need,157,y+70,300,36,19,Dim,TextAnchor.MiddleLeft);
        Button("返回",515,y+26,144,70);
        Text($"攻击 {a.attack}    暴击 {a.crit*100:F1}%    攻速 {a.haste/Siege.Hero.Rate:F2}    移速 {a.speed:F2}",40,y+120,640,38,21);
        Text($"城防 {500+a.armor}     拾取 {a.reach:F2}     强化石 {GearBag.stones}",40,y+158,640,38,21,Gold);
        for(int i=0;i<4;i++){
            var g=GearBag.Worn(i);float x=59+i%2*308,b=y+207+i/2*65;
            RectAt(x,b,294,58,Deep,.7f,12);
            Text(Gear.Slots[i]+"   "+(g==null?"未装备":g.Name),x,b,294,58,21,g?.Color??Dim);
        }
        Text("装备背包  ·  "+(page+1)+" / "+Max(1,(GearBag.bag.Count+5)/6),60,y+344,600,50,23,Gold);
        Text("◀",65,y+342,100,54,27);Text("▶",555,y+342,100,54,27);
        if(GearBag.bag.Count==0)Text("击败首领，获得第一件装备",40,y+458,640,72,25,Dim);
        for(int i=0;i<6;i++){
            var g=Item(i);if(g==null)continue;var r=ItemRect(i);
            RectAt(r.x,r.y,r.width,r.height,selected==g?0x34639A:Deep,.94f,13);
            RectAt(r.x+8,r.y+13,5,42,g.Color);
            Text(g.Name+(g.worn?"  已穿戴":""),r.x,r.y,r.width,r.height,21,g.Color);
        }
        if(selected==null)return;
        Text(Gear.Slots[selected.slot]+"  ·  "+selected.Name,40,y+640,640,56,27,selected.Color);
        Text(selected.Stats,40,y+698,640,44,18);
        var old=GearBag.Worn(selected.slot);
        Text(confirm!=null?"再次点击分解，获得 "+selected.Salvage+" 强化石":
            old!=null&&old!=selected?"当前 "+old.Stats:selected.plus==10?"已满级":"强化消耗 "+selected.Cost+" 强化石",36,y+750,648,54,18,Dim);
        Button(selected.worn?"卸下":"装备",60,y+830,186,82,true);
        Button("强化",267,y+830,186,82,GearBag.stones>=selected.Cost&&selected.plus<10);
        if(!selected.worn)Button(confirm!=null?"确认":"分解",474,y+830,186,82);
    }
    void ArmoryTap(V p){
        p.y-=BagY;
        if(new Rect(515,26,144,70).Contains(p)){armoryOpen=false;Play(0);return;}
        if(p.y>=342&&p.y<398){
            if(p.x<180&&page>0)page--;
            if(p.x>540&&(page+1)*6<GearBag.bag.Count)page++;
            selected=Item(0);confirm=null;return;
        }
        for(int i=0;i<4;i++)if(new Rect(59+i%2*308,207+i/2*65,294,58).Contains(p)){
            selected=GearBag.Worn(i);confirm=null;return;
        }
        for(int i=0;i<6;i++)if(ItemRect(i).Contains(p+V.up*BagY)){selected=Item(i);confirm=null;return;}
        if(selected==null)return;
        if(new Rect(60,830,186,82).Contains(p)){
            if(selected.worn)selected.worn=false;else GearBag.Equip(selected);
        }else if(new Rect(267,830,186,82).Contains(p)){
            if(!GearBag.Enhance(selected)){Play(3);return;}
        }else if(!selected.worn&&new Rect(474,830,186,82).Contains(p)){
            if(confirm!=selected){confirm=selected;return;}
            GearBag.Salvage(selected);page=0;selected=Item(0);
        }else return;
        confirm=null;profile.Save();Play(2);
    }
}
