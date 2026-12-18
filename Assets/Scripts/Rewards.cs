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
    bool armoryOpen,firstWin,replayWin;
    Armory GearBag=>profile.hero;
    Rect BagButton=>new Rect(366,top,144,64);
    bool chestMap;
    int PrizeStage=>chestMap?chosen:stage;
    static string StarsText(int count)=>new string('★',count)+new string('☆',3-count);
    Rect TierRect(int tier)=>new Rect(73+tier*195,Mid-275,184,148);
    void RewardGUI(){
        int i=PrizeStage,best=profile.stars[i];
        float y=Mid-414;
        if(!chestMap&&replayWin){
            Panel(36,Mid-274,648,548);
            Text(Campaign.Stages[i].name+"  ·  重刷胜利",40,Mid-246,640,60,36,Gold);
            Text(previous==50?"英雄已满级":"英雄经验 +"+Campaign.ReplayXp,40,Mid-163,640,68,40,Green);
            Text("英雄 Lv."+previous+" → Lv."+GearBag.level,40,Mid-82,640,48,26);
            Bar(130,Mid-17,460,20,GearBag.level==50?1:(float)GearBag.xp/GearBag.Need,Gold);
            Text(GearBag.level==50?"满级":GearBag.xp+" / "+GearBag.Need,40,Mid+11,640,40,21,Dim);
            Text("今日剩余 "+profile.Tickets(Profile.Today)+" 次挑战",40,Mid+68,640,46,23);
            Button("重刷  -1",74,Mid+149,264,76);
            Button("返回地图",374,Mid+149,268,76,true);
            return;
        }
        Panel(36,y,648,828);
        Text(Campaign.Stages[i].name+(chestMap?"  ·  星级宝箱":"  ·  守城胜利"),46,y+14,628,54,33,Gold);
        Text((chestMap?"最佳成绩  "+StarsText(best):"本次 "+StarsText(earned)+"    最佳 "+StarsText(best)),40,y+71,640,48,29);
        for(int n=0;n<3;n++){
            var r=TierRect(n);bool done=profile.Claimed(i,n),can=n<best&&!done;
            Panel(r.x,r.y,r.width,r.height,can?0x1F654D:0x162F52,can?Gold:0x577497);
            Text(new string('★',n+1),r.x,r.y+6,r.width,36,24,n<best?Gold:Dim);
            float x=r.center.x,b=r.y+46;
            int rim=done?0x8496AD:can?Gold:0x6C7991;
            RectAt(x-38,b,76,51,rim,1,10);
            RectAt(x-33,b+5,66,41,can?0xB85D26:Ink,1,5);
            RectAt(x-38,b+19,76,5,rim);RectAt(x-8,b+15,16,16,rim,1,4);
            Text(done?"已领取":can?"开宝箱":n==0?"守住城池":n==1?"耐久 40% 以上":"耐久 80% 以上",r.x,r.y+102,r.width,38,22,can?Gold:Dim);
        }
        if(reward!=null){
            DrawGear(reward,new Rect(252,y+295,216,201));
            Text(reward.Name+"   ·   英雄 Lv."+previous+" → "+GearBag.level,45,y+495,630,42,25,reward.Color);
            Text(reward.Stats,44,y+540,632,38,18);
            Text("经验 +"+gained+"    强化石 +"+materials,45,y+582,630,40,24,Gold);
            Button(reward.worn?"已装备":"立即装备",174,y+634,372,68,!reward.worn);
        }else{
            Text(profile.Pending(i)?"点击上方宝箱领取奖励":best==3?"三星宝箱已领完":"每个星级可领取一次奖励",50,y+339,620,64,31,Gold);
            Text("一星  守住城池     二星  耐久 40% 以上     三星  耐久 80% 以上",40,y+429,640,54,21);
            Text("每箱含随机装备，经验和强化石",40,y+494,640,52,23,Dim);
            if(!chestMap&&firstWin&&i+1<Campaign.Stages.Length)
                Text("已解锁  "+Campaign.Stages[i+1].name+" · "+Campaign.Unlocks[i+1],40,y+585,640,62,26,Gold);
        }
        if(!chestMap)Button(best==3?"重刷  -1":"再战  -1",74,y+727,264,76);
        else Text(profile.Pending(i)?"还有宝箱可领取":best==3?"三星已完成":"星级宝箱",74,y+727,264,76,23,Dim);
        Button("返回地图",374,y+727,268,76,true);
    }
    void RewardTap(V p){
        int i=PrizeStage;
        if(!chestMap&&replayWin){
            if(new Rect(74,Mid+149,264,76).Contains(p))StartLevel(i);
            else if(new Rect(374,Mid+149,268,76).Contains(p))GoMap();
            return;
        }
        for(int n=0;n<3;n++)if(TierRect(n).Contains(p)){
            int level=GearBag.level;
            var drop=profile.Claim(i,n,new System.Random(Random.Range(0,int.MaxValue)),out int xp,out int stones);
            if(drop==null)return;
            reward=drop;previous=level;gained=xp;materials=stones;
            profile.Save();Play(2);return;
        }
        float y=Mid-414;
        if(reward!=null&&new Rect(174,y+634,372,68).Contains(p)&&!reward.worn){
            GearBag.Equip(reward);profile.Save();Play(2);
        }else if(!chestMap&&new Rect(74,y+727,264,76).Contains(p))StartLevel(i);
        else if(new Rect(374,y+727,268,76).Contains(p)){
            if(chestMap){chestMap=false;reward=null;}else GoMap();
        }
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
        if(GearBag.bag.Count==0)Text("领取星级宝箱获得第一件装备",40,y+458,640,72,25,Dim);
        for(int i=0;i<6;i++){
            var g=Item(i);if(g==null)continue;var r=ItemRect(i);
            RectAt(r.x,r.y,r.width,r.height,selected==g?0x34639A:Deep,.94f,13);
            RectAt(r.x+8,r.y+13,5,42,g.Color);
            Text(g.Name+(g.worn?"  已穿戴":""),r.x,r.y,r.width,r.height,21,g.Color);
        }
        if(selected==null)return;
        DrawGear(selected,new Rect(53,y+647,160,160));
        Text(Gear.Slots[selected.slot]+"  ·  "+selected.Name,212,y+640,444,56,25,selected.Color);
        Text(selected.Stats,212,y+698,444,44,15);
        var old=GearBag.Worn(selected.slot);
        Text(confirm!=null?"再次点击分解，获得 "+selected.Salvage+" 强化石":
            old!=null&&old!=selected?"当前 "+old.Stats:selected.plus==10?"已满级":"强化消耗 "+selected.Cost+" 强化石",212,y+750,444,54,15,Dim);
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
